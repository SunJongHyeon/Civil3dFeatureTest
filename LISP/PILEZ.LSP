;;; ------------------------------------------------------------
;;; PILEZ.LSP
;;; 말뚝 중심선(선/폴리선) + EL=0 기준점
;;; → X좌표 기준 왼쪽→오른쪽 정렬로
;;;    Z(BASE) / Z(TOP) / Length 계산 + 번호텍스트 생성 + CSV 출력
;;;    + Z값/길이 배율 입력 기능
;;;    + CSV 저장경로/파일명 직접 선택 기능
;;; ------------------------------------------------------------

(vl-load-com)

;;; ---------- 유틸 함수들 ----------

(defun _get-line-endpoints (ent / ed p1 p2)
  (setq ed (entget ent))
  (setq p1 (cdr (assoc 10 ed)))
  (setq p2 (cdr (assoc 11 ed)))
  (list p1 p2)
)

(defun _get-lwpoly-pts (ent / ed pts d)
  (setq ed  (entget ent))
  (setq pts nil)
  (foreach d ed
    (if (= (car d) 10)
      (setq pts (cons (cdr d) pts))
    )
  )
  (reverse pts)
)

(defun _get-poly-pts (ent / pts e ed)
  (setq pts nil)
  (setq e (entnext ent))
  (while (and e
              (/= (cdr (assoc 0 (setq ed (entget e)))) "SEQEND"))
    (if (= (cdr (assoc 0 ed)) "VERTEX")
      (setq pts (cons (cdr (assoc 10 ed)) pts))
    )
    (setq e (entnext e))
  )
  (reverse pts)
)

(defun _get-entity-pts (ent / type)
  (setq type (cdr (assoc 0 (entget ent))))
  (cond
    ((= type "LINE")      (_get-line-endpoints ent))
    ((= type "LWPOLYLINE")(_get-lwpoly-pts ent))
    ((= type "POLYLINE")  (_get-poly-pts ent))
    (T nil)
  )
)

(defun _get-entity-topbot (ent / pts topP botP)
  (setq pts (_get-entity-pts ent))
  (if pts
    (progn
      (setq topP (car pts)
            botP (car pts))
      (foreach p (cdr pts)
        (if (> (cadr p) (cadr topP)) (setq topP p))
        (if (< (cadr p) (cadr botP)) (setq botP p))
      )
      (list topP botP)
    )
  )
)

(defun _ensure-layer (lname)
  (if (not (tblsearch "LAYER" lname))
    (entmake
      (list
        (cons 0 "LAYER")
        (cons 2 lname)
        (cons 70 0)
        (cons 62 4)
      )
    )
  )
)

(defun _make-pile-text (pt str / z p3 sty)
  (setq sty (getvar "TEXTSTYLE"))
  (setq z (if (= (length pt) 3) (nth 2 pt) 0.0))
  (setq p3 (list (car pt) (cadr pt) z))

  (entmake
    (list
      (cons 0 "TEXT")
      (cons 8 "##말뚝번호")
      (cons 10 p3)
      (cons 40 0.5)
      (cons 1  str)
      (cons 50 0.0)
      (cons 7  sty)
      (cons 72 0)
      (cons 73 0)
    )
  )
)

(defun _write-csv (filename dataList / f)
  (setq f (open filename "w"))
  (if f
    (progn
      (write-line "Index,Z(BASE),Z(TOP),Length" f)
      (foreach row dataList
        (write-line
          (strcat
            (itoa (nth 0 row)) ","
            (rtos (nth 2 row) 2 4) ","
            (rtos (nth 1 row) 2 4) ","
            (rtos (nth 3 row) 2 4)
          )
          f
        )
      )
      (close f)
    )
  )
)

;;; ---------- 메인 명령 ----------

(defun c:PILEZ (/ ss basePt baseY
                 n cnt ent topbot topP botP
                 topZ botZ len pileList sorted
                 idx resultList labelPt repX
                 scaleF dwgName defaultPath csvPath)

  (_ensure-layer "##말뚝번호")
  (setq resultList nil pileList nil)

  (princ "\n[PILEZ] 말뚝 Z값 + 길이 + 넘버링 + CSV + 사용자 지정 저장경로")

  ;; 1) 말뚝 선택
  (setq ss
    (ssget
      '((0 . "LINE,LWPOLYLINE,POLYLINE"))
    )
  )
  (if (not ss) (progn (princ "\n선택 없음.") (exit)))

  ;; 2) 기준점
  (setq basePt (getpoint "\nEL=0 기준점 선택: "))
  (if (not basePt) (exit))
  (setq baseY (cadr basePt))

  ;; 3) 배율
  (setq scaleF (getreal "\nZ값/길이에 적용할 배율 입력 <1.0>: "))
  (if (or (null scaleF) (= scaleF 0.0))
    (setq scaleF 1.0)
  )

  ;; 4) LIST 구성
  (setq n (sslength ss) cnt 0)
  (while (< cnt n)
    (setq ent (ssname ss cnt))
    (setq topbot (_get-entity-topbot ent))
    (if topbot
      (progn
        (setq topP (car topbot))
        (setq botP (cadr topbot))
        (setq repX (car topP))
        (setq pileList (cons (list repX ent topP botP) pileList))
      )
    )
    (setq cnt (1+ cnt))
  )

  (setq sorted
    (vl-sort pileList
      (function
        (lambda (a b) (< (car a) (car b)))
      )
    )
  )

  ;; 5) 계산 + 넘버링
  (setq idx 1 resultList nil)

  (foreach item sorted
    (setq topP (nth 2 item))
    (setq botP (nth 3 item))

    (setq topZ (* scaleF (- (cadr topP) baseY)))
    (setq botZ (* scaleF (- (cadr botP) baseY)))
    (setq len (abs (- topZ botZ)))

    (setq resultList
      (append resultList (list (list idx topZ botZ len)))
    )

    (setq labelPt
      (list (car topP) (+ (cadr topP) 1.0) 0.0))
    (_make-pile-text labelPt (itoa idx))

    (princ
      (strcat
        "\n말뚝 #" (itoa idx)
        "  Z(BASE)=" (rtos botZ 2 4)
        "  Z(TOP)="  (rtos topZ 2 4)
        "  Length="  (rtos len 2 4)
      )
    )

    (setq idx (1+ idx))
  )

  ;; 6) CSV 저장 경로 선택
  (setq dwgName (getvar "DWGNAME"))
  (setq defaultPath (getvar "DWGPREFIX"))

  (setq csvPath
    (getfiled
      "CSV 파일 저장 위치 및 이름 지정"
      (strcat defaultPath "PILE_Z_RESULT.csv")
      "csv"
      1
    )
  )

  (if csvPath
    (_write-csv csvPath resultList)
    (progn
      (princ "\nCSV 저장이 취소되었습니다.")
      (princ)
      (exit)
    )
  )

  (princ
    (strcat
      "\n\n[PILEZ] 완료"
      "\nCSV 저장 위치: " csvPath
    )
  )

  (princ)
)

(princ "\nPILEZ 명령이 로드되었습니다. 명령창에 PILEZ 입력.")
(princ)
