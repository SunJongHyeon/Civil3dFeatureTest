;; ============================================================
;; PZNUMX_VTX.lsp  (PZNUMX + STRATVTX 로직 통합)
;;
;; 목적:
;; - 기존 PZNUMX의 "inters/샘플링 교차" 대신,
;;   STRATVTX 방식(지층 폴리라인 '정점'이 말뚝 중심선 위에 있는지)으로 교차점을 확정
;; - 확정된 정점에 POINT 생성(확인용 유지)
;; - 그 정점의 Y값을 기준점(EL)로 환산하여 CSV에 "지층 열" 형태로 출력
;;
;; CSV 형식:
;;   PILE_ID,Z(TOP),Z(BASE),지층1,지층2,지층3,...
;;
;; 도면 출력(확인용 유지):
;; - 말뚝번호 텍스트: ##말뚝번호
;; - 지층 정점 교차점 POINT: ##지층교차점
;;
;; 교차점 선택 규칙(STRATVTX PICK):
;; - 지층 정점들 중 "말뚝 위에 놓이는 정점"(tol 이내) 후보 수집
;; - 말뚝 TOP 이하 후보 중 Y가 가장 큰 정점(=위에서 아래로 첫 교차 정점) 1개 선택
;;
;; 명령어: PZNUMX
;; ============================================================

(vl-load-com)

;; ---------- utils ----------
(defun _ensureLayer (lname colorIndex /)
  (if (not (tblsearch "LAYER" lname))
    (command "_.-LAYER" "_M" lname "_C" (itoa colorIndex) lname "")
  )
  lname
)

(defun _getObj (e) (vlax-ename->vla-object e))
(defun _curveStart (e) (vlax-curve-getStartPoint (_getObj e)))
(defun _curveEnd   (e) (vlax-curve-getEndPoint   (_getObj e)))

(defun _flat0 (p) (list (car p) (cadr p) 0.0))
(defun _dist2d (a b) (distance (_flat0 a) (_flat0 b)))

(defun _ssToList (ss / i lst)
  (setq lst '() i 0)
  (while (< i (sslength ss))
    (setq lst (cons (ssname ss i) lst))
    (setq i (1+ i))
  )
  (reverse lst)
)

(defun _midPt (e / sp ep)
  (setq sp (_curveStart e))
  (setq ep (_curveEnd e))
  (list (/ (+ (car sp) (car ep)) 2.0)
        (/ (+ (cadr sp) (cadr ep)) 2.0)
        (/ (+ (caddr sp) (caddr ep)) 2.0))
)

(defun _textMC (pt txt layer height rot /)
  (command "_.-LAYER" "_S" layer "")
  (command "_.TEXT" "_J" "_MC" pt height rot txt)
)

(defun _makePoint (pt layer /)
  (command "_.-LAYER" "_S" layer "")
  (command "_.POINT" (_flat0 pt))
)

(defun _csvEscape (s)
  (if (null s) (setq s ""))
  (if (or (wcmatch s "*,*") (wcmatch s "*\"*"))
    (strcat "\"" (vl-string-subst "\"\"" "\"" s) "\"")
    s
  )
)

(defun _rtosOrBlank (v)
  (if (null v) "" (rtos v 2 3))
)

(defun _writeCsv (path header rows / fp)
  (setq fp (open path "w"))
  (if (null fp) nil
    (progn
      (write-line header fp)
      (foreach r rows (write-line r fp))
      (close fp)
      T
    )
  )
)

;; ---------- Elevation model (Y axis fixed) ----------
(defun _elevAtPt (pt basePt baseEL)
  (+ baseEL (- (cadr pt) (cadr basePt)))
)

(defun _pileTopBasePts (pile / sp ep)
  (setq sp (_curveStart pile))
  (setq ep (_curveEnd pile))
  (if (>= (cadr sp) (cadr ep))
    (list sp ep) ;; (TOP BASE)
    (list ep sp)
  )
)

;; ---------- Direction & sorting ----------
(defun _dot2d (a b) (+ (* (car a) (car b)) (* (cadr a) (cadr b))))
(defun _len2d (v) (sqrt (+ (* (car v) (car v)) (* (cadr v) (cadr v)))))

(defun _getDirVecFromTwoPiles ( / e1 e2 p1 p2 v)
  (setq e1 (car (entsel "\n진행방향 지정: 1번째 말뚝 중심선 선택: ")))
  (if (null e1) (progn (prompt "\n취소.") (exit)))
  (setq e2 (car (entsel "\n진행방향 지정: 2번째 말뚝 중심선 선택: ")))
  (if (null e2) (progn (prompt "\n취소.") (exit)))

  (setq p1 (_midPt e1))
  (setq p2 (_midPt e2))
  (setq v  (list (- (car p2) (car p1)) (- (cadr p2) (cadr p1)) 0.0))

  (if (< (_len2d v) 1e-9)
    (progn (prompt "\n두 말뚝이 같은 위치로 인식되어 방향을 만들 수 없습니다.") (exit))
  )
  v
)

(defun _sortByDir (pileList dirVec / d2)
  (setq d2 (list (car dirVec) (cadr dirVec) 0.0))
  (vl-sort pileList
    (function
      (lambda (a b)
        (< (_dot2d (_midPt a) d2) (_dot2d (_midPt b) d2))
      )
    )
  )
)

;; ---------- Strat pick (name + entity, order preserved) ----------
(defun _pickStratLines ( / pairs ent name)
  (setq pairs '())
  (prompt "\n지층선/암선을 하나씩 선택하고 이름을 입력하세요.")
  (prompt "\n끝내려면 Enter(선택 없이 종료).")
  (while (setq ent (car (entsel "\n지층선 선택(Enter=종료): ")))
    (setq name (getstring T "\n이 지층선 이름 입력(예: 토사/풍화암/연암/경암): "))
    (if (= name "") (setq name "STRAT"))
    (setq pairs (append pairs (list (list name ent))))
  )
  pairs
)

;; ============================================================
;; STRATVTX core (vertex-based pick on pile)
;; ============================================================

(defun _polyVertices (e / o name n i pts p)
  (setq o (_getObj e))
  (setq name (vla-get-ObjectName o))
  (cond
    ((= name "AcDbLine")
     (list (_curveStart e) (_curveEnd e)))

    ((= name "AcDbSpline")
     ;; SPLINE은 정점 개념이 애매 -> 50등분 샘플로 대체(가능하면 폴리라인 변환 권장)
     (setq pts '() n 50 i 0)
     (while (<= i n)
       (setq p (vlax-curve-getPointAtParam o
                 (+ (vlax-curve-getStartParam o)
                    (* (/ (float i) (float n))
                       (- (vlax-curve-getEndParam o) (vlax-curve-getStartParam o))))))
       (setq pts (cons p pts))
       (setq i (1+ i))
     )
     (reverse pts))

    (T
     ;; LWPOLYLINE / POLYLINE: 정수 param을 꼭지점으로 간주
     (setq pts '())
     (setq n (fix (vlax-curve-getEndParam o)))
     (setq i 0)
     (while (<= i n)
       (setq pts (cons (vlax-curve-getPointAtParam o i) pts))
       (setq i (1+ i))
     )
     (reverse pts)))
)

(defun _closestOnPile (pileObj pt)
  (vlax-curve-getClosestPointTo pileObj pt)
)

(defun _pickVertexDownwardFirst (pile strat tol topPt / pileObj topY best bestY vtx cp d)
  ;; 지층 정점 중 "말뚝 위" (tol)인 후보를 모으고,
  ;; TOP 이하 중 Y가 가장 큰 정점을 선택
  (setq pileObj (_getObj pile))
  (setq topY (cadr (_flat0 topPt)))
  (setq best nil bestY nil)

  (foreach vtx (_polyVertices strat)
    (setq cp (_closestOnPile pileObj vtx))
    (setq d (_dist2d vtx cp))
    (if (<= d tol)
      (if (<= (cadr (_flat0 vtx)) (+ topY 1e-6))
        (if (or (null bestY) (> (cadr (_flat0 vtx)) bestY))
          (progn
            (setq best (_flat0 vtx))
            (setq bestY (cadr best))
          )
        )
      )
    )
  )
  best
)

(defun _pileId (prefix n)
  (if (or (null prefix) (= prefix ""))
    (itoa n)
    (strcat prefix (itoa n))
  )
)

;; ============================================================
;; MAIN: PZNUMX
;; ============================================================
(defun c:PZNUMX ( / ssPiles piles dirVec sorted
                    prefix startNo basePt baseEL
                    stratPairs
                    tol
                    layNo layPt
                    txtH rot txtOffset
                    csvPath header rows
                    i pile pileNo pileId topBase topPt basePtPile zTop zBase
                    pair hit hitZ line mid)

  (prompt "\n=== PZNUMX(VTX): 정점기반 교차점 POINT + CSV(지층열) ===")

  ;; Piles
  (prompt "\n말뚝 중심선(라인/폴리선)을 선택하세요.")
  (setq ssPiles (ssget '((0 . "LINE,LWPOLYLINE,POLYLINE,SPLINE"))))
  (if (null ssPiles) (progn (prompt "\n선택된 말뚝이 없습니다.") (princ) (exit)))
  (setq piles (_ssToList ssPiles))

  ;; Direction & sorting
  (setq dirVec (_getDirVecFromTwoPiles))
  (setq sorted (_sortByDir piles dirVec))

  ;; Prefix optional
  (setq prefix (getstring T "\n말뚝 ID 접두어(prefix) 입력(예: B) / 숫자만이면 Enter: "))

  ;; Start number
  (setq startNo (getint "\n시작 번호 입력 <1>: "))
  (if (null startNo) (setq startNo 1))

  ;; Layers & text
  (setq layNo "##말뚝번호")
  (_ensureLayer layNo 4)
  (setq txtH (getreal "\n말뚝번호 글자높이 <0.5>: "))
  (if (null txtH) (setq txtH 0.5))
  (setq rot 0.0)
  (setq txtOffset (getreal "\n번호 텍스트를 +Y로 올릴 거리(없으면 0) <0>: "))
  (if (null txtOffset) (setq txtOffset 0.0))

  (setq layPt "##지층교차점")
  (_ensureLayer layPt 2)

  ;; Base point & EL
  (setq basePt (getpoint "\nEL 기준점(기준점) 선택: "))
  (if (null basePt) (progn (prompt "\n취소.") (princ) (exit)))
  (setq baseEL (getreal "\n기준점의 EL 값 입력 (예: 12.345): "))
  (if (null baseEL) (progn (prompt "\nEL 입력이 필요합니다.") (princ) (exit)))

  ;; Strata (order preserved)
  (setq stratPairs (_pickStratLines))
  (if (null stratPairs) (progn (prompt "\n지층선을 선택하지 않았습니다. 종료합니다.") (princ) (exit)))

  ;; Tolerance for vertex-on-pile test
  (setq tol (getreal "\n정점-말뚝 일치 허용오차 tol <0.01>: "))
  (if (or (null tol) (<= tol 0.0)) (setq tol 0.01))

  ;; CSV path
  (setq csvPath (getfiled "CSV 저장 위치/이름 지정" "PZNUMX_RESULT.csv" "csv" 1))
  (if (null csvPath) (progn (prompt "\nCSV 저장 취소.") (princ) (exit)))

  ;; Header
  (setq header "PILE_ID,Z(TOP),Z(BASE)")
  (foreach pair stratPairs
    (setq header (strcat header "," (_csvEscape (car pair))))
  )

  ;; Rows
  (setq rows '())
  (setq i 0)

  (foreach pile sorted
    (setq pileNo (+ startNo i))
    (setq pileId (_pileId prefix pileNo))

    (setq topBase (_pileTopBasePts pile))
    (setq topPt (car topBase))
    (setq basePtPile (cadr topBase))

    (setq zTop  (_elevAtPt topPt basePt baseEL))
    (setq zBase (_elevAtPt basePtPile basePt baseEL))

    ;; Draw pile label (check)
    (setq mid (_midPt pile))
    (_textMC (list (car mid) (+ (cadr mid) txtOffset) (caddr mid))
             pileId layNo txtH rot)

    ;; Start CSV line
    (setq line
      (strcat
        (_csvEscape pileId) ","
        (_rtosOrBlank zTop) ","
        (_rtosOrBlank zBase)
      )
    )

    ;; Each strat => vertex-based pick, create point, append EL
    (foreach pair stratPairs
      (setq hit (_pickVertexDownwardFirst pile (cadr pair) tol topPt))
      (if hit
        (progn
          (_makePoint hit layPt) ; 확인용 점 생성
          (setq hitZ (_elevAtPt hit basePt baseEL))
        )
        (setq hitZ nil)
      )
      (setq line (strcat line "," (_rtosOrBlank hitZ)))
    )

    (setq rows (append rows (list line)))
    (setq i (1+ i))
  )

  (if (_writeCsv csvPath header rows)
    (prompt (strcat "\n완료! (정점기반) 교차점 POINT + CSV 저장: " csvPath))
    (prompt "\nCSV 저장 실패(경로/권한 확인).")
  )

  (princ)
)
