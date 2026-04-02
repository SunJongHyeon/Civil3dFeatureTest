(vl-load-com)

;========================
; Utility
;========================
(defun _pt3 (p)
  (cond
    ((and (listp p) (= (length p) 3)) p)
    ((and (listp p) (= (length p) 2)) (list (car p) (cadr p) 0.0))
    (t nil)
  )
)

(defun _getAxisValue (ename axis / obj typ p)
  (setq obj (vlax-ename->vla-object ename))
  (setq typ (vla-get-ObjectName obj))

  (cond
    ((or (= typ "AcDbLine") (= typ "AcDbPolyline"))
     (setq p (_pt3 (vlax-curve-getStartPoint obj)))
     (if (null p) (progn (princ "\n[오류] 기준선 점 추출 실패") (exit)))
     (if (= axis 'X) (car p) (cadr p))
    )
    ((= typ "AcDbXline")
     (setq p (vlax-safearray->list (vlax-variant-value (vla-get-BasePoint obj))))
     (setq p (_pt3 p))
     (if (null p) (progn (princ "\n[오류] XLINE BasePoint 추출 실패") (exit)))
     (if (= axis 'X) (car p) (cadr p))
    )
    (t
     (princ (strcat "\n[오류] 기준선은 LINE/XLINE만 지원. 현재: " typ))
     (exit)
    )
  )
)

;========================
; Centerline generation (X-direction) for closed polylines
; - Auto close if open
; - Layer: @띠장center, RED
;========================
(setq *CENTERX_VTOL_RATIO* 0.02) ; 수직 판정 허용치

(defun _EnsureLayer (layName /)
  (if (not (tblsearch "LAYER" layName))
    (entmake
      (list
        (cons 0 "LAYER")
        (cons 2 layName)
        (cons 70 0)
        (cons 62 1) ; RED (ACI 1)
        (cons 6 "CONTINUOUS")
      )
    )
  )
  layName
)

(defun _ClosePolyline (e / obj ed typ)
  (setq typ (cdr (assoc 0 (entget e))))
  (cond
    ((= typ "LWPOLYLINE")
      (setq obj (vlax-ename->vla-object e))
      (if (= :vlax-false (vla-get-Closed obj))
        (vla-put-Closed obj :vlax-true)
      )
    )
    ((= typ "POLYLINE")
      (setq ed (entget e))
      (if (= 0 (logand 1 (cdr (assoc 70 ed))))
        (progn
          (setq ed (subst (cons 70 (logior 1 (cdr (assoc 70 ed))))
                          (assoc 70 ed)
                          ed))
          (entmod ed)
          (entupd e)
        )
      )
    )
  )
)

(defun _LWVertices (e / obj coords pts)
  (setq obj (vlax-ename->vla-object e))
  (setq coords (vlax-get obj 'Coordinates))
  (setq pts '())
  (while coords
    (setq pts (cons (list (car coords) (cadr coords) 0.0) pts))
    (setq coords (cddr coords))
  )
  (reverse pts)
)

(defun _OldPLVertices (e / ed n pts)
  (setq pts '())
  (setq n (entnext e))
  (while (and n (/= "SEQEND" (cdr (assoc 0 (entget n)))))
    (setq ed (entget n))
    (if (= "VERTEX" (cdr (assoc 0 ed)))
      (setq pts (cons (list (car (cdr (assoc 10 ed)))
                            (cadr (cdr (assoc 10 ed)))
                            0.0) pts))
    )
    (setq n (entnext n))
  )
  (reverse pts)
)

(defun _GetVertices (e)
  (cond
    ((= (cdr (assoc 0 (entget e))) "LWPOLYLINE") (_LWVertices e))
    ((= (cdr (assoc 0 (entget e))) "POLYLINE")   (_OldPLVertices e))
    (t nil)
  )
)

(defun _GetBBox (pts / minx miny maxx maxy)
  (setq minx (car (car pts))
        maxx minx
        miny (cadr (car pts))
        maxy miny)
  (foreach p (cdr pts)
    (setq minx (min minx (car p))
          maxx (max maxx (car p))
          miny (min miny (cadr p))
          maxy (max maxy (cadr p))))
  (list minx miny maxx maxy)
)

(defun _MakeCenterLine (p1 p2 layName)
  ; LINE 생성 + 레이어/색상 강제(RED)
  (entmakex
    (list
      (cons 0 "LINE")
      (cons 8 layName)
      (cons 62 1)
      (cons 10 p1)
      (cons 11 p2)
    )
  )
)

(defun _CreateCenterlineFromPL (e layName / pts n i p1 p2 dx dy mids left right yavg bb entLine)
  (_ClosePolyline e)
  (setq pts (_GetVertices e))
  (if (or (null pts) (< (length pts) 3))
    nil
    (progn
      (setq mids '())
      (setq n (length pts))
      (setq i 0)

      (while (< i n)
        (setq p1 (nth i pts))
        (setq p2 (nth (rem (+ i 1) n) pts)) ; 닫힌 루프
        (setq dx (abs (- (car p2) (car p1))))
        (setq dy (abs (- (cadr p2) (cadr p1))))

        ; 수직(거의 Y방향) 선분이면 중점 저장
        (if (>= dy (* dx (/ 1.0 (max *CENTERX_VTOL_RATIO* 1e-9))))
          (setq mids
                (cons (list (/ (+ (car p1) (car p2)) 2.0)
                            (/ (+ (cadr p1) (cadr p2)) 2.0))
                      mids))
        )
        (setq i (1+ i))
      )

      (if (>= (length mids) 2)
        (progn
          (setq left  (car (vl-sort mids '(lambda (a b) (< (car a) (car b))))))
          (setq right (car (reverse (vl-sort mids '(lambda (a b) (< (car a) (car b)))))))
          (setq yavg (/ (+ (cadr left) (cadr right)) 2.0))
          (setq entLine
            (_MakeCenterLine
              (list (car left)  yavg 0.0)
              (list (car right) yavg 0.0)
              layName
            )
          )
        )
        (progn
          (setq bb (_GetBBox pts))
          (setq yavg (/ (+ (nth 1 bb) (nth 3 bb)) 2.0))
          (setq entLine
            (_MakeCenterLine
              (list (nth 0 bb) yavg 0.0)
              (list (nth 2 bb) yavg 0.0)
              layName
            )
          )
        )
      )
      entLine
    )
  )
)

;========================
; Main command: WALER_CSV
;========================
(defun c:WALER_CSV ( / *error*
                      ss ssPL ssCreated i ent obj
                      x0Ent z0Ent x0 z0
                      unitChoice scale csvFile file
                      p1 p2 sp dist len el
                      layName entLine cnt)

  (vl-load-com)

  (defun *error* (msg)
    (if file (close file))
    (princ (strcat "\n에러: " msg))
    (princ)
  )

  (setq layName (_EnsureLayer "@띠장center"))
  (setq ssCreated nil)
  (setq cnt 0)

  ;; [0/4] (추가) 폴리선 선택 -> 중심선 자동 생성
  (princ "\n[0/4] 중심선 생성 대상 폴리선을 선택하세요 (Enter=건너뛰기)...")
  (setq ssPL (ssget '((0 . "LWPOLYLINE,POLYLINE"))))

  (if ssPL
    (progn
      (setq ssCreated (ssadd))
      (setq i 0)
      (command "_.UNDO" "_BEGIN")
      (while (< i (sslength ssPL))
        (setq ent (ssname ssPL i))
        (setq entLine (_CreateCenterlineFromPL ent layName))
        (if entLine
          (progn
            (ssadd entLine ssCreated)
            (setq cnt (1+ cnt))
          )
        )
        (setq i (1+ i))
      )
      (command "_.UNDO" "_END")
      (if (> cnt 0)
        (progn
          (princ (strcat "\n- 중심선 자동 생성: " (itoa cnt) "개 (@띠장center, RED)"))
          (setq ss ssCreated) ; 자동 생성된 중심선으로 CSV 진행
        )
        (princ "\n- 생성된 중심선이 없습니다. 다음 단계에서 직접 선택하세요.")
      )
    )
  )

  ;; 1) 중심선 선택 (자동 생성이 없으면 기존 방식)
  (if (null ss)
    (progn
      (princ "\n[1/4] 띠장 중심선(LINE/LWPOLYLINE)을 선택하세요...")
      (setq ss (ssget '((0 . "LINE,LWPOLYLINE"))))
      (if (null ss) (progn (princ "\n중심선 선택이 없습니다. 종료.") (exit)))
    )
    (princ "\n[1/4] 자동 생성된 중심선으로 진행합니다...")
  )

  ;; 2) X=0 기준선 선택
  (princ "\n[2/4] X=0 기준선(LINE 또는 XLINE)을 선택하세요...")
  (setq x0Ent (car (entsel "\nX=0 기준선 선택: ")))
  (if (null x0Ent) (progn (princ "\n선택 취소. 종료.") (exit)))
  (setq x0 (_getAxisValue x0Ent 'X))

  ;; 3) Z=0 기준선 선택 (Y=0 기준)
  (princ "\n[3/4] Z=0 기준선(LINE 또는 XLINE)을 선택하세요...")
  (setq z0Ent (car (entsel "\nZ=0 기준선 선택: ")))
  (if (null z0Ent) (progn (princ "\n선택 취소. 종료.") (exit)))
  (setq z0 (_getAxisValue z0Ent 'Y))

  ;; 4) 출력 단위 스케일 (입력은 m 고정)
;; 4) 출력 단위 선택 (M / MM)
(initget "M MM m mm")
(setq unitChoice (getkword "\n출력 단위 선택 [M/MM] <M> : "))

(if (null unitChoice)
  (setq unitChoice "M") ; 기본값 M
)

(setq unitChoice (strcase unitChoice)) ; 대문자 변환

(cond
  ((= unitChoice "M")
   (setq scale 1.0)
  )
  ((= unitChoice "MM")
   (setq scale 1000.0)
  )
  (t
   (princ "\n[오류] 단위 입력 실패. M 또는 MM만 허용됩니다.")
   (exit)
  )
)

  ;; CSV 저장
  (setq csvFile (getfiled "CSV 파일 저장" "waler_data.csv" "csv" 1))
  (if (null csvFile) (progn (princ "\n저장 취소. 종료.") (exit)))

  (setq file (open csvFile "w"))
  (write-line "Distance_from_X0,Length,EL_REL" file)

  ;; 중심선별 계산
  (setq i 0)
  (while (< i (sslength ss))
    (setq ent (ssname ss i))
    (setq obj (vlax-ename->vla-object ent))

    (setq p1 (_pt3 (vlax-curve-getStartPoint obj)))
    (setq p2 (_pt3 (vlax-curve-getEndPoint obj)))

    (if (and p1 p2)
      (progn
        ;; 좌->우 진행방향: X 작은 점을 Start
        (if (<= (car p1) (car p2)) (setq sp p1) (setq sp p2))

        ;; Distance_from_X0 (Start 기준)
        (setq dist (* (abs (- (car sp) x0)) scale))

        ;; Length
        (setq len (* (vlax-curve-getDistAtParam obj (vlax-curve-getEndParam obj)) scale))

        ;; EL_REL = StartY - Z0Y
        (setq el (* (- (cadr sp) z0) scale))

        (write-line
          (strcat (rtos dist 2 3) "," (rtos len 2 3) "," (rtos el 2 3))
          file
        )
      )
      (princ "\n[경고] 점 추출 실패 객체 1개 스킵")
    )
    (setq i (1+ i))
  )

  (close file)
  (setq file nil)
  (princ (strcat "\nCSV 생성 완료: " csvFile))
  (princ)
)

(princ "\n명령어 로드됨: WALER_CSV (폴리선 자동 Close + 중심선 자동 생성 포함)")
(princ)