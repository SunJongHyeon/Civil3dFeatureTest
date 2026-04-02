;;; ============================================================
;;; EXPROCKBOLT_SAFE_BASE_CLEAN.lsp (AutoCAD 2024 / Visual LISP)
;;; Command: EXPROCKBOLT
;;;
;;; - basePt + baseEL 기준 (PILECSV와 동일)
;;; - 전개도 배율 = 1.0 고정
;;; - 도면 단위(m/mm) / 출력 단위(m/mm) 적용
;;; - UCS/WCS 혼선 방지: basePt는 WCS로 변환
;;; - 에러 방지: bbox/inspt/closestpoint 실패 시 안전하게 스킵
;;; - 매칭: bbox 후보 -> 최단거리 / 후보 없으면 tol 이내 fallback
;;; - EL이 음수로 나오면 절댓값 적용(항상 양수 출력)
;;; ============================================================

(vl-load-com)

(defun _err (msg)
  (if (and msg (/= msg "Function cancelled") (/= msg "quit / exit abort"))
    (princ (strcat "\n[오류] " msg))
  )
  (princ)
)

(defun _fmt (x) (rtos x 2 3))

;; ------------------ 안전 BoundingBox ------------------
(defun _get-bbox-safe (ename / obj mn mx r)
  (setq obj (vlax-ename->vla-object ename))
  (setq r (vl-catch-all-apply 'vla-getBoundingBox (list obj 'mn 'mx)))
  (if (vl-catch-all-error-p r)
    nil
    (list (vlax-safearray->list mn) (vlax-safearray->list mx))
  )
)

(defun _bbox-overlap2D (mn1 mx1 mn2 mx2)
  (and mn1 mx1 mn2 mx2
       (<= (car mn1) (car mx2))
       (<= (car mn2) (car mx1))
       (<= (cadr mn1) (cadr mx2))
       (<= (cadr mn2) (cadr mx1)))
)

(defun _centerX_bbox (ename / bb mn mx)
  (setq bb (_get-bbox-safe ename))
  (if (not bb)
    nil
    (progn
      (setq mn (car bb)  mx (cadr bb))
      (/ (+ (car mn) (car mx)) 2.0)
    )
  )
)

;; ------------------ 안전 삽입점 ------------------
(defun _inspt-safe (blk / ed p)
  (setq ed (entget blk))
  (setq p (cdr (assoc 10 ed)))
  (if (and (listp p) (>= (length p) 2)) p nil)
)

;; ------------------ 안전 최단거리 ------------------
(defun _dist_curve_pt_safe (crv pt / cpt r)
  (cond
    ((or (null crv) (null pt)) 1e99)
    (T
     (setq r (vl-catch-all-apply 'vlax-curve-getClosestPointTo (list crv pt)))
     (if (vl-catch-all-error-p r)
       1e99
       (progn
         (setq cpt r)
         (if (and (listp cpt) (>= (length cpt) 2))
           (distance pt cpt)
           1e99
         )
       )
     )
    )
  )
)

;; ------------------ 도면 좌표 단위 입력 (m/mm) ------------------
(defun _getDrawUnitInfo (/ u drawUnit drawToMeter)
  (while
    (progn
      (setq u (getstring T "\n도면 좌표 단위 입력 (m/mm/미터/밀리미터) <m>: "))
      (if (or (null u) (= (vl-string-trim " " u) "")) (setq u "m"))
      (setq u (strcase (vl-string-trim " " u)))
      (cond
        ((member u '("M" "미터")) (setq drawUnit "m"  drawToMeter 1.0) nil)
        ((member u '("MM" "밀리미터")) (setq drawUnit "mm" drawToMeter 0.001) nil)
        (T (prompt "\n잘못된 입력입니다. 예) m, mm, 미터, 밀리미터") T)
      )
    )
  )
  (list drawUnit drawToMeter)
)

;; ------------------ CSV 출력 단위 입력 (m/mm) ------------------
(defun _getOutUnitInfo (/ u outUnit outFactor)
  (while
    (progn
      (setq u (getstring T "\nCSV 출력 단위 입력 (m/mm/미터/밀리미터) <m>: "))
      (if (or (null u) (= (vl-string-trim " " u) "")) (setq u "m"))
      (setq u (strcase (vl-string-trim " " u)))
      (cond
        ((member u '("M" "미터")) (setq outUnit "m"  outFactor 1.0) nil)
        ((member u '("MM" "밀리미터")) (setq outUnit "mm" outFactor 1000.0) nil)
        (T (prompt "\n잘못된 입력입니다. 예) m, mm, 미터, 밀리미터") T)
      )
    )
  )
  (list outUnit outFactor)
)

;; ------------------ blk -> best pile index 찾기 (안전) ------------------
(defun _find-best-pile-safe (blkEnt pileEnames tol / bbB mnB mxB ip
                                  i pileEnt bbP mnP mxP
                                  bestIdx bestDist dist
                                  candFound
                                  bestIdxAll bestDistAll)

  (setq ip (_inspt-safe blkEnt))
  (if (not ip)
    (list nil 1e99)
    (progn
      (setq bbB (_get-bbox-safe blkEnt))
      (if bbB
        (progn (setq mnB (car bbB)) (setq mxB (cadr bbB)))
        (progn (setq mnB nil) (setq mxB nil))
      )

      ;; 1) bbox 겹침 후보 중 최단거리
      (setq bestIdx nil)
      (setq bestDist 1e99)
      (setq candFound nil)

      (setq i 0)
      (while (< i (length pileEnames))
        (setq pileEnt (nth i pileEnames))
        (setq bbP (_get-bbox-safe pileEnt))
        (if bbP
          (progn
            (setq mnP (car bbP)  mxP (cadr bbP))
            (if (_bbox-overlap2D mnB mxB mnP mxP)
              (progn
                (setq candFound T)
                (setq dist (_dist_curve_pt_safe pileEnt ip))
                (if (< dist bestDist)
                  (progn (setq bestDist dist) (setq bestIdx (1+ i)))
                )
              )
            )
          )
        )
        (setq i (1+ i))
      )

      (if candFound
        (list bestIdx bestDist)
        (progn
          ;; 2) 후보가 없으면 전체 최단거리 + tol 체크
          (setq bestIdxAll nil)
          (setq bestDistAll 1e99)

          (setq i 0)
          (while (< i (length pileEnames))
            (setq pileEnt (nth i pileEnames))
            (setq dist (_dist_curve_pt_safe pileEnt ip))
            (if (< dist bestDistAll)
              (progn (setq bestDistAll dist) (setq bestIdxAll (1+ i)))
            )
            (setq i (1+ i))
          )

          (if (and bestIdxAll (<= bestDistAll tol))
            (list bestIdxAll bestDistAll)
            (list nil 1e99)
          )
        )
      )
    )
  )
)

;; ------------------ 메인 ------------------
(defun c:EXPROCKBOLT ( / *error*
                        ssPiles ssBolts
                        drawInfo drawUnit drawToMeter
                        outInfo outUnit outFactor
                        basePt basePtW baseEL
                        tol
                        i e cx pilePairs pilesSorted pileEnames
                        pileMap kv
                        b blk ip ret bestIdx
                        dY el_m el_out
                        maxCnt csvPath fh row vals
                        totalBolts matched skipNoMatch skipBadPile)

  (setq *error* _err)

  (setq totalBolts 0)
  (setq matched 0)
  (setq skipNoMatch 0)
  (setq skipBadPile 0)

  ;; 1) 말뚝
  (princ "\n[EXPROCKBOLT] 말뚝 중심선 선택 (LINE/LWPOLYLINE/POLYLINE)...")
  (setq ssPiles (ssget '((0 . "LINE,LWPOLYLINE,POLYLINE"))))
  (if (not ssPiles)
    (progn (princ "\n말뚝 선택 없음.") (exit))
  )

  ;; 2) 락볼트 블럭
  (princ "\n[EXPROCKBOLT] 락볼트 블럭(INSERT) 선택...")
  (setq ssBolts (ssget '((0 . "INSERT"))))
  (if (not ssBolts)
    (progn (princ "\n블럭 선택 없음.") (exit))
  )

  ;; 3) 도면 단위
  (setq drawInfo (_getDrawUnitInfo))
  (setq drawUnit (car drawInfo))
  (setq drawToMeter (cadr drawInfo))

  ;; 4) 출력 단위
  (setq outInfo (_getOutUnitInfo))
  (setq outUnit (car outInfo))
  (setq outFactor (cadr outInfo))

  ;; 5) 기준점/기준EL (basePt는 UCS일 수 있으니 WCS로 변환)
  (setq basePt (getpoint "\n기준 포인트 선택: "))
  (if (not basePt) (progn (princ "\n기준점 선택 취소.") (exit)))
  (setq basePtW (trans basePt 1 0)) ; UCS -> WCS

  (setq baseEL (getreal "\n기준 EL 입력 (m): "))
  (if (not baseEL) (progn (princ "\n기준 EL 입력 취소.") (exit)))

  ;; 6) tol (도면 단위 기준)
  (setq tol
    (getreal
      (strcat "\n허용거리 tol 입력 (도면 단위: " drawUnit ") <"
              (if (= drawUnit "mm") "200.0" "0.20")
              ">: ")
    )
  )
  (if (not tol) (setq tol (if (= drawUnit "mm") 200.0 0.20)))

  ;; 7) 말뚝 좌->우 정렬
  (setq pilePairs '())
  (setq i 0)
  (while (< i (sslength ssPiles))
    (setq e (ssname ssPiles i))
    (setq cx (_centerX_bbox e))
    (if cx
      (setq pilePairs (cons (list e cx) pilePairs))
      (setq skipBadPile (1+ skipBadPile))
    )
    (setq i (1+ i))
  )

  (if (null pilePairs)
    (progn (princ "\n유효한 말뚝(bbox 가능)이 없습니다.") (exit))
  )

  (setq pilesSorted (vl-sort pilePairs '(lambda (a b) (< (cadr a) (cadr b)))))
  (setq pileEnames (mapcar 'car pilesSorted))

  ;; pileMap init: ( (1 . ()) (2 . ()) ... )
  (setq pileMap '())
  (setq i 1)
  (while (<= i (length pileEnames))
    (setq pileMap (cons (cons i '()) pileMap))
    (setq i (1+ i))
  )
  (setq pileMap (reverse pileMap))

  ;; 8) 블럭 처리
  (setq b 0)
  (while (< b (sslength ssBolts))
    (setq blk (ssname ssBolts b))
    (setq totalBolts (1+ totalBolts))

    (setq ip (_inspt-safe blk))
    (if (not ip)
      (setq skipNoMatch (1+ skipNoMatch))
      (progn
        (setq ret (_find-best-pile-safe blk pileEnames tol))
        (setq bestIdx (car ret))

        (if bestIdx
          (progn
            ;; ============================
            ;; EL 계산(배율=1.0)
            ;; dY(m) = (baseY - boltY) * drawToMeter
            ;; el_m  = baseEL + abs(dY)   -> 항상 양수
            ;; ============================
            (setq dY   (* (- (cadr basePtW) (cadr ip)) drawToMeter))
            (setq el_m (+ baseEL (abs dY)))

            (setq kv (assoc bestIdx pileMap))
            (setq pileMap (subst (cons bestIdx (cons el_m (cdr kv))) kv pileMap))

            (setq matched (1+ matched))
          )
          (setq skipNoMatch (1+ skipNoMatch))
        )
      )
    )

    (setq b (1+ b))
  )

  ;; 9) 말뚝별 EL 내림차순 정렬 + maxCnt
  (setq maxCnt 0)
  (foreach kv pileMap
    (setq maxCnt (max maxCnt (length (cdr kv))))
  )
  (setq pileMap
    (mapcar '(lambda (kv2) (cons (car kv2) (vl-sort (cdr kv2) '>))) pileMap)
  )

  ;; 10) CSV 저장
  (setq csvPath
    (getfiled "CSV 저장"
              (strcat (getvar "DWGPREFIX") "RockBolt.csv")
              "csv" 1)
  )
  (if (not csvPath) (progn (princ "\n저장 취소.") (exit)))

  (setq fh (open csvPath "w"))
  (if (not fh) (progn (princ "\n파일 open 실패.") (exit)))

  ;; 헤더
  (setq row "PileNo")
  (setq i 1)
  (while (<= i maxCnt)
    (setq row (strcat row ",EL" (itoa i) "(" outUnit ")"))
    (setq i (1+ i))
  )
  (write-line row fh)

  ;; 데이터
  (foreach kv pileMap
    (setq row (itoa (car kv)))
    (setq vals (cdr kv))
    (repeat maxCnt
      (if vals
        (progn
          (setq el_out (* (car vals) outFactor))
          (setq row (strcat row "," (_fmt el_out)))
          (setq vals (cdr vals))
        )
        (setq row (strcat row ","))
      )
    )
    (write-line row fh)
  )

  (close fh)

  (princ (strcat "\n완료: " csvPath))
  (princ (strcat "\n[요약] 총블럭=" (itoa totalBolts)
                 " / 매칭=" (itoa matched)
                 " / 매칭실패=" (itoa skipNoMatch)
                 " / 말뚝bbox실패=" (itoa skipBadPile)))
  (princ)
)

(princ "\nEXPROCKBOLT 로드 완료. 명령창에 EXPROCKBOLT 입력.")
(princ)
