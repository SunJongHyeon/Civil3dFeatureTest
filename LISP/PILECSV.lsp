(vl-load-com)

;; ------------------ 안전 문자열 변환 + 안전 결합 ------------------
(defun _S (x) (vl-princ-to-string x))
(defun _SCAT (lst) (apply 'strcat (mapcar '_S lst)))

;; ------------------ Variant / SafeArray / List -> List ------------------
(defun _toList (v)
  (cond
    ((= (type v) 'VARIANT) (_toList (vlax-variant-value v)))
    ((= (type v) 'SAFEARRAY) (vlax-safearray->list v))
    ((listp v) v)
    (T nil)
  )
)

;; ------------------ 도면 좌표 단위 입력 (m 또는 mm) ------------------
(defun _getDrawingUnitScale (/ u scale)
  (while
    (progn
      (setq u (getstring T "\n도면 좌표 단위 입력 (m/mm/미터/밀리미터) <m>: "))
      (if (or (null u) (= (vl-string-trim " " u) "")) (setq u "m"))
      (setq u (strcase (vl-string-trim " " u)))
      (cond
        ((member u '("M" "미터"))
          (setq scale 1.0) nil
        )
        ((member u '("MM" "밀리미터"))
          (setq scale 0.001) nil ;; mm -> m
        )
        (T (prompt "\n잘못된 입력입니다. 예) m, mm, 미터, 밀리미터") T)
      )
    )
  )
  scale
)

;; ------------------ CSV 출력 단위 (m 또는 mm) ------------------
(defun _getOutputUnitFactor (/ u outUnit outFactor)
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

;; ------------------ Polyline 좌표 -> 점 리스트 ------------------
(defun _flatToPts (flat / pts)
  (cond
    ((and flat (= (rem (length flat) 3) 0))
      (setq pts '())
      (while flat
        (setq pts (cons (list (car flat) (cadr flat) (caddr flat)) pts))
        (setq flat (cdddr flat))
      )
      (reverse pts)
    )
    ((and flat (= (rem (length flat) 2) 0))
      (setq pts '())
      (while flat
        (setq pts (cons (list (car flat) (cadr flat) 0.0) pts))
        (setq flat (cddr flat))
      )
      (reverse pts)
    )
    (T '())
  )
)

(defun _getPolylinePts (obj / raw flat)
  (setq raw (vlax-get obj 'Coordinates))
  (setq flat (_toList raw))
  (_flatToPts flat)
)

;; ------------------ Upper(Y max), Lower(Y min), midX ------------------
(defun _calcUpperLowerMidX (pts / upper lower sumX cnt p)
  (setq upper (car pts))
  (setq lower (car pts))
  (setq sumX 0.0)
  (setq cnt 0)
  (foreach p pts
    (if (> (cadr p) (cadr upper)) (setq upper p))
    (if (< (cadr p) (cadr lower)) (setq lower p))
    (setq sumX (+ sumX (car p)))
    (setq cnt (1+ cnt))
  )
  (list upper lower (/ sumX (float cnt)))
)

;; ------------------ 메인 명령: PILECSV ------------------
(defun c:PILECSV
  (/ ss basePt baseEL
     scaleToMeter
     outInfo outUnit outFactor
     i ent obj oname sp ep pts res
     upperPt lowerPt midX
     upperELm lowerELm upperOut lowerOut
     piles sorted filepath file idx rec
     totalSelected kept skipUnknown skipBadGeom skipNoMid)

  (prompt "\n말뚝 중심선 객체를 선택하세요 (LINE / LWPOLYLINE / POLYLINE).")
  (setq ss (ssget '((0 . "LINE,LWPOLYLINE,POLYLINE"))))
  (if (null ss)
    (progn (prompt "\n객체가 선택되지 않았습니다.") (princ) (exit))
  )

  (setq totalSelected (sslength ss))
  (setq kept 0 skipUnknown 0 skipBadGeom 0 skipNoMid 0)

  ;; ✅ 도면 좌표 단위 입력(중요!)
  (setq scaleToMeter (_getDrawingUnitScale))

  (setq basePt (getpoint "\n기준 포인트를 선택하세요: "))
  (setq baseEL (getreal "\n기준 포인트의 EL 값을 입력하세요 (단위: m): "))

  ;; CSV 출력 단위만 질문
  (setq outInfo (_getOutputUnitFactor))
  (setq outUnit (car outInfo))
  (setq outFactor (cadr outInfo))

  ;; 데이터 수집
  (setq piles '())
  (setq i 0)

  (repeat totalSelected
    (setq ent (ssname ss i))
    (setq obj (vlax-ename->vla-object ent))
    (setq oname (vla-get-objectname obj))

    (setq upperPt nil lowerPt nil midX nil)

    (cond
      ;; ---------------- LINE ----------------
      ((= oname "AcDbLine")
        (setq sp (_toList (vlax-get obj 'StartPoint)))
        (setq ep (_toList (vlax-get obj 'EndPoint)))
        (if (and sp ep)
          (progn
            (if (>= (cadr sp) (cadr ep))
              (progn (setq upperPt sp) (setq lowerPt ep))
              (progn (setq upperPt ep) (setq lowerPt sp))
            )
            (setq midX (/ (+ (car sp) (car ep)) 2.0))
          )
          (setq skipBadGeom (1+ skipBadGeom))
        )
      )

      ;; ---------------- POLYLINE ----------------
      ((or (= oname "AcDbPolyline") (= oname "AcDb2dPolyline") (= oname "AcDb3dPolyline"))
        (setq pts (_getPolylinePts obj))
        (if (>= (length pts) 2)
          (progn
            (setq res (_calcUpperLowerMidX pts))
            (setq upperPt (nth 0 res))
            (setq lowerPt (nth 1 res))
            (setq midX (nth 2 res))
          )
          (setq skipBadGeom (1+ skipBadGeom))
        )
      )

      ;; ---------------- UNKNOWN ----------------
      (T (setq skipUnknown (1+ skipUnknown)))
    )

    ;; ✅ 스킵 카운트 중복 방지:
    ;;    unknown/badgeom에서 이미 카운트 올렸으면 여기서 또 NoMid 올리지 않도록
    (if (and upperPt lowerPt midX)
      (progn
        ;; ✅ 핵심 수정: 도면 좌표차 -> m로 환산 후 EL(m)에 더함
        (setq upperELm (+ baseEL (* (- (cadr upperPt) (cadr basePt)) scaleToMeter)))
        (setq lowerELm (+ baseEL (* (- (cadr lowerPt) (cadr basePt)) scaleToMeter)))

        ;; piles: (midX upperELm lowerELm)
        (setq piles (cons (list midX upperELm lowerELm) piles))
        (setq kept (1+ kept))
      )
      (progn
        ;; 여기서 NoMid는 "객체 타입은 맞는데 결과가 안 나온 경우"만 카운트하고 싶음
        ;; Unknown/BadGeom은 이미 위에서 카운트 되었으니 제외
        (if (and
              (not (= oname "AcDbLine"))
              (not (= oname "AcDbPolyline"))
              (not (= oname "AcDb2dPolyline"))
              (not (= oname "AcDb3dPolyline"))
            )
          ;; unknown이면 위에서 처리됨 -> 아무 것도 안 함
          nil
          ;; line/polyline인데 upper/lower/midX가 nil이면 NoMid
          (setq skipNoMid (1+ skipNoMid))
        )
      )
    )

    (setq i (1+ i))
  )

  (if (null piles)
    (progn (prompt "\n유효한 데이터가 없습니다.") (princ) (exit))
  )

  ;; midX 오름차순 정렬
  (setq sorted (vl-sort piles '(lambda (a b) (< (car a) (car b)))))

  (setq filepath (getfiled "CSV 파일 저장" "pile_upper_lower.csv" "csv" 1))
  (if (null filepath)
    (progn (prompt "\n파일 저장이 취소되었습니다.") (princ) (exit))
  )

  (setq file (open filepath "w"))
  (write-line (_SCAT (list "No,Upper.Z(" outUnit "),Lower.Z(" outUnit ")")) file)

  (setq idx 1)
  (foreach rec sorted
    (setq upperOut (* (nth 1 rec) outFactor))
    (setq lowerOut (* (nth 2 rec) outFactor))
    (write-line
      (_SCAT (list
        idx ","
        (rtos upperOut 2 3) ","
        (rtos lowerOut 2 3)
      ))
      file
    )
    (setq idx (1+ idx))
  )

  (close file)

  (prompt
    (_SCAT (list
      "\nCSV 생성 완료."
      "\n도면좌표단위=" (if (= scaleToMeter 1.0) "m" "mm")
      " (scaleToMeter=" scaleToMeter ")"
      "\n출력단위=" outUnit
      "\n선택=" totalSelected
      " / 유효=" kept
      " / 스킵(Unknown)=" skipUnknown
      " / 스킵(BadGeom)=" skipBadGeom
      " / 스킵(NoMid)=" skipNoMid
    ))
  )
  (princ)
)
