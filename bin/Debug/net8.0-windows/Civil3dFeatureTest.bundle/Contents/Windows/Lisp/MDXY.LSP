;;; ============================================================
;;; MDXY - 블록(INSERT) 기반 좌표 추출 + 회전값 + 넘버링 + CSV 저장
;;; - 명령어: MDXY
;;; - 선택: 블록(INSERT) 드래그 선택
;;; - 방향: 블록 2개 선택(첫째->둘째), 추적 정렬로 꺾임 대응
;;; - 레이어: ###sheet추출번호 (없으면 생성)
;;; - 넘버 TEXT 높이: 100
;;; - CSV 헤더: No,X,Y,Z,단면형상 회전  (회전=deg)
;;; - CSV 좌표 배율(축척) 적용 옵션: XYZ에만 적용
;;; ============================================================

(vl-load-com)

(defun _ensure-layer (lname /)
  (if (not (tblsearch "LAYER" lname))
    (entmakex
      (list (cons 0 "LAYER")
            (cons 2 lname)
            (cons 70 0)
            (cons 62 7)
            (cons 6 "Continuous")))
  )
  lname
)

(defun _make-text (ins txt h layer /)
  (entmakex
    (list (cons 0 "TEXT")
          (cons 8 layer)
          (cons 10 ins)
          (cons 40 h)
          (cons 1 txt)
          (cons 7 (getvar "TEXTSTYLE"))
          (cons 50 0.0)
          (cons 72 1)
          (cons 73 2)
          (cons 11 ins)))
)

(defun _vsub2d (a b) (list (- (car a) (car b)) (- (cadr a) (cadr b))))
(defun _vdot2d (a b) (+ (* (car a) (car b)) (* (cadr a) (cadr b))))
(defun _vlen2d (v) (sqrt (+ (* (car v) (car v)) (* (cadr v) (cadr v)))))

(defun _dist2 (a b / dx dy)
  (setq dx (- (car a) (car b))
        dy (- (cadr a) (cadr b)))
  (+ (* dx dx) (* dy dy))
)

(defun _vunit2d (v / l)
  (setq l (_vlen2d v))
  (if (< l 1e-9) (list 0.0 0.0) (list (/ (car v) l) (/ (cadr v) l)))
)

(defun _rad->deg (r)
  (* 180.0 (/ r pi))
)

(defun _csvline_scaled (no pt rot_rad scale / x y z rot_deg)
  ;; XYZ만 scale 적용, 회전은 deg로 출력
  (setq x (* (car pt) scale))
  (setq y (* (cadr pt) scale))
  (setq z (* (if (caddr pt) (caddr pt) 0.0) scale))
  (setq rot_deg (_rad->deg (if rot_rad rot_rad 0.0)))
  (strcat
    (itoa no) ","
    (rtos x 2 6) ","
    (rtos y 2 6) ","
    (rtos z 2 6) ","
    (rtos rot_deg 2 6)
  )
)

(defun _nearest_item_by_pt (items refPt / best bestd it d)
  ;; items: ( (ename pt rot) ... )
  (setq best nil bestd nil)
  (foreach it items
    (setq d (_dist2 (cadr it) refPt))
    (if (or (not bestd) (< d bestd))
      (progn (setq best it) (setq bestd d)))
  )
  best
)

(defun _remove_item_by_ename (ename items / out it)
  (setq out '())
  (foreach it items
    (if (not (= (car it) ename))
      (setq out (cons it out)))
  )
  (reverse out)
)

(defun _pick_next_trace_item (curPt dir items wAlign wDist / best bestScore it p v u align d score)
  ;; score = wAlign*align - wDist*distance
  (setq best nil bestScore nil)
  (foreach it items
    (setq p (cadr it))
    (setq v (_vsub2d p curPt))
    (setq d (_vlen2d v))
    (if (> d 1e-9)
      (progn
        (setq u (_vunit2d v))
        (setq align (_vdot2d u dir))
        (setq score (- (* wAlign align) (* wDist d)))
        (if (or (not bestScore) (> score bestScore))
          (progn (setq best it) (setq bestScore score)))
      )
    )
  )
  best
)

(defun c:MDXY (/ layerName txtH offX offY
                ssIns dirE1 dirE2 ed1 ed2 p1 p2
                startNo curNo outScale
                filePath fp
                items i en ed pt rot
                curItem curPt dir nextItem ordered
                wAlign wDist insPt)

  (setq layerName "###sheet추출번호")
  (_ensure-layer layerName)

  ;; 넘버 TEXT 높이 100
  (setq txtH 100.0)
  (setq offX (* 2.0 txtH))
  (setq offY (* 2.0 txtH))

  ;; 시작번호
  (setq startNo (getint "\n말뚝 시작번호를 입력하세요 (예: 1, 101): "))
  (if (not startNo) (setq startNo 1))

  ;; CSV 출력 배율(축척) - XYZ에만 적용
  (setq outScale (getreal "\nCSV로 내보낼 좌표 배율을 입력하세요 (예: 1/100이면 100, 1:1이면 1) <1>: "))
  (if (or (not outScale) (<= outScale 0.0)) (setq outScale 1.0))

  ;; 블록(INSERT) 선택
  (prompt "\n[1/4] 좌표값을 뽑을 블록(INSERT)을 드래그로 선택하세요: ")
  (setq ssIns (ssget '((0 . "INSERT"))))
  (if (not ssIns)
    (progn (prompt "\n블록 선택이 없습니다.") (princ))
    (progn
      ;; 방향 블록 2개 선택
      (prompt "\n[2/4] 추출 순서(방향)를 정할 블록 2개를 선택하세요.\n첫번째 블록: ")
      (setq dirE1 (car (entsel)))
      (prompt "두번째 블록: ")
      (setq dirE2 (car (entsel)))

      (if (or (not dirE1) (not dirE2))
        (progn (prompt "\n방향 블록 선택이 올바르지 않습니다.") (princ))
        (progn
          (setq ed1 (entget dirE1))
          (setq ed2 (entget dirE2))
          (setq p1 (cdr (assoc 10 ed1)))
          (setq p2 (cdr (assoc 10 ed2)))

          ;; 아이템 목록: (ename pt rot)
          (setq items '())
          (setq i 0)
          (while (< i (sslength ssIns))
            (setq en (ssname ssIns i))
            (setq ed (entget en))
            (setq pt (cdr (assoc 10 ed)))
            (setq rot (cdr (assoc 50 ed))) ; radians, 없으면 nil
            (setq items (cons (list en pt rot) items))
            (setq i (1+ i))
          )
          (setq items (reverse items))

          ;; 시작 아이템: p1에 가장 가까운 블록
          (setq curItem (_nearest_item_by_pt items p1))
          (if (not curItem)
            (progn (prompt "\n선택된 블록에서 시작점을 찾지 못했습니다.") (princ))
            (progn
              (setq curPt (cadr curItem))
              (setq dir (_vunit2d (_vsub2d p2 p1)))

              ;; 추적 정렬 가중치(기본)
              (setq wAlign 1000.0)
              (setq wDist  1.0)

              (setq ordered (list curItem))
              (setq items (_remove_item_by_ename (car curItem) items))

              (while items
                (setq nextItem (_pick_next_trace_item curPt dir items wAlign wDist))
                (if (not nextItem) (setq nextItem (car items))) ; 안전장치

                (setq dir (_vunit2d (_vsub2d (cadr nextItem) curPt)))
                (setq curItem nextItem)
                (setq curPt (cadr curItem))

                (setq ordered (append ordered (list curItem)))
                (setq items (_remove_item_by_ename (car curItem) items))
              )

              ;; 저장 경로/파일명
              (prompt "\n[3/4] CSV(엑셀용) 저장 경로/파일명을 지정하세요: ")
              (setq filePath (getfiled "Save CSV" (getvar "DWGPREFIX") "csv" 1))

              (if (not filePath)
                (progn (prompt "\n저장이 취소되었습니다.") (princ))
                (progn
                  (setq fp (open filePath "w"))
                  (if (not fp)
                    (progn (prompt "\n파일을 열 수 없습니다.") (princ))
                    (progn
                      ;; ✅ 헤더 (요청 반영)
                      (write-line "No,X,Y,Z,단면형상 회전" fp)

                      (prompt "\n[4/4] 넘버링 생성 및 CSV 기록 중...")
                      (setq curNo startNo)

                      (foreach it ordered
                        (setq pt (cadr it))
                        (setq rot (caddr it))

                        ;; 넘버링(도면좌표 기준)
                        (setq insPt (list (+ (car pt) offX) (+ (cadr pt) offY) (if (caddr pt) (caddr pt) 0.0)))
                        (_make-text insPt (itoa curNo) txtH layerName)

                        ;; CSV (XYZ만 배율 적용 + 회전 deg)
                        (write-line (_csvline_scaled curNo pt rot outScale) fp)

                        (setq curNo (1+ curNo))
                      )

                      (close fp)
                      (prompt
                        (strcat
                          "\n완료! 총 " (itoa (- curNo startNo)) "개 블록 좌표+회전을 추출했습니다."
                          "\nCSV 저장 위치: " filePath
                        )
                      )
                    )
                  )
                )
              )
            )
          )
        )
      )
    )
  )
  (princ)
)

(princ "\nCommand loaded: MDXY")
(princ)
