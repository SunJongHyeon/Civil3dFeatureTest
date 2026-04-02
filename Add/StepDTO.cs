using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.Colors;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.EditorInput;
using Autodesk.AutoCAD.Geometry;
using Autodesk.AutoCAD.Runtime;
using Autodesk.Civil.ApplicationServices;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Civil3dFeatureTest
{
    /// <summary>
    /// 단 정보를 저장하는 클래스
    /// </summary>
    public class StepInfo
    {
        public double MinX { get; set; }
        public double MaxX { get; set; }
        public double MinY { get; set; }
        public double MaxY { get; set; }
    }

    public class EdgeInfo
    {
        public Point2d A;
        public Point2d B;
        public int Count;
    }

    /// <summary>
    /// 구간 정보를 저장하는 클래스
    /// </summary>
    public class SegmentInfo
    {
        public int StepNumber { get; set; }
        public int SegmentNumber { get; set; }
        public double StartX { get; set; }
        public double EndX { get; set; }
        public double Length { get; set; }
        public int Option { get; set; }
        public string Description { get; set; }
        public double L1 { get; set; }  // FL Line용: 원점부터 시작점까지
        public double L2 { get; set; }  // FL Line용: 시작점부터 끝점까지
    }

    #region 안쓰는 코드
    //public class Class1
    //{
    //    [CommandMethod("ERWDCommand")]
    //    public void CombinePolyTest()
    //    {
    //        Document doc = Application.DocumentManager.MdiActiveDocument;
    //        Database db = doc.Database;
    //        Editor ed = doc.Editor;
    //        CivilDocument cdoc = CivilApplication.ActiveDocument;

    //        using (doc.LockDocument())
    //        {
    //            using(Transaction tr = db.TransactionManager.StartTransaction())
    //            {
    //                BlockTable bt = tr.GetObject(db.BlockTableId, OpenMode.ForRead) as BlockTable;
    //                BlockTableRecord btr = tr.GetObject(bt[BlockTableRecord.ModelSpace], OpenMode.ForWrite) as BlockTableRecord;

    //                TypedValue[] typedValues = new TypedValue[]
    //                {
    //                    new TypedValue((int)DxfCode.Operator, "<OR"),
    //                    new TypedValue((int)DxfCode.Start, "LWPOLYLINE"),
    //                    new TypedValue((int)DxfCode.Start, "LINE"),
    //                    new TypedValue((int)DxfCode.Operator, "OR>")
    //                };

    //                PromptSelectionOptions pso = new PromptSelectionOptions();
    //                pso.MessageForAdding = "\nDrag Region";
    //                pso.MessageForRemoval = "\nDrag Region";

    //                SelectionFilter oSF = new SelectionFilter(typedValues);
    //                PromptSelectionResult psr = ed.GetSelection(pso, oSF);

    //                if (psr.Status != PromptStatus.OK)
    //                    return;

    //                //1.    
    //                //Brick = 
    //                List<Polyline> brickPolylines = new List<Polyline>();
    //                //flLine = Grid
    //                List<Line> flLines = new List<Line>();

    //                double minX = double.MaxValue, minY = double.MaxValue;
    //                double maxX = double.MinValue, maxY = double.MinValue;

    //                foreach (ObjectId objectId in psr.Value.GetObjectIds())
    //                {   
    //                    Entity ent = tr.GetObject(objectId, OpenMode.ForRead) as Entity;

    //                    if (ent == null)
    //                        continue;

    //                    if (ent is Polyline pl && pl.Layer == "BRICK")
    //                    {
    //                        minX = Math.Min(minX, pl.Bounds.Value.MinPoint.X);
    //                        minY = Math.Min(minY, pl.Bounds.Value.MinPoint.Y);
    //                        maxX = Math.Max(maxX, pl.Bounds.Value.MaxPoint.X);
    //                        maxY = Math.Max(maxY, pl.Bounds.Value.MaxPoint.Y);
    //                        brickPolylines.Add(pl);

    //                    }
    //                    else if (ent is Line ln && IsFlNumberLayer(ln.Layer))
    //                    {
    //                        minX = Math.Min(minX, Math.Min(ln.StartPoint.X, ln.EndPoint.X));
    //                        minY = Math.Min(minY, Math.Min(ln.StartPoint.Y, ln.EndPoint.Y));
    //                        maxX = Math.Max(maxX, Math.Min(ln.StartPoint.X, ln.EndPoint.X));
    //                        maxY = Math.Max(maxY, Math.Min(ln.StartPoint.Y, ln.EndPoint.Y));
    //                        flLines.Add(ln);
    //                    }
    //                }

    //                //if (brickPolylines.Count > 0)
    //                //{
    //                //    DrawOuterBoundaryFromConvexHull(brickPolylines, btr, tr);
    //                //}

    //                //// 2. BRICK 폴리라인들의 Y값을 기준으로 단 정보 추출
    //                //// 최소 Y값을 기준점으로 사용
    //                //Point3d minPoint = new Point3d(minX, minY, 0);

    //                //// BRICK 폴리라인들을 Y값(MinPoint.Y) 기준으로 정렬
    //                //var sortedBricks = brickPolylines
    //                //    .OrderBy(p => p.Bounds.Value.MinPoint.Y)
    //                //    .ToList();

    //                if (brickPolylines.Count > 0)
    //                {
    //                    DrawOuterBoundaryFromEdges(brickPolylines, btr, tr);
    //                }

    //                //// 단 정보를 저장할 리스트 (각 단의 Y범위와 X범위)
    //                //List<StepInfo> steps = new List<StepInfo>();

    //                //double tolerance = 0.001; // Y값 비교 허용 오차

    //                //foreach (var brick in sortedBricks)
    //                //{
    //                //    double brickMinY = brick.Bounds.Value.MinPoint.Y;
    //                //    double brickMaxY = brick.Bounds.Value.MaxPoint.Y;
    //                //    double brickMinX = brick.Bounds.Value.MinPoint.X;
    //                //    double brickMaxX = brick.Bounds.Value.MaxPoint.X;

    //                //    // 기존 단에 속하는지 확인 (같은 Y 범위)
    //                //    StepInfo existingStep = steps.FirstOrDefault(s => 
    //                //        Math.Abs(s.MinY - brickMinY) < tolerance && 
    //                //        Math.Abs(s.MaxY - brickMaxY) < tolerance);

    //                //    if (existingStep != null)
    //                //    {
    //                //        // 기존 단의 X 범위 확장
    //                //        existingStep.MinX = Math.Min(existingStep.MinX, brickMinX);
    //                //        existingStep.MaxX = Math.Max(existingStep.MaxX, brickMaxX);
    //                //    }
    //                //    else
    //                //    {
    //                //        // 새로운 단 추가
    //                //        steps.Add(new StepInfo
    //                //        {
    //                //            MinY = brickMinY,
    //                //            MaxY = brickMaxY,
    //                //            MinX = brickMinX,
    //                //            MaxX = brickMaxX
    //                //        });
    //                //    }
    //                //}

    //                //// 단을 Y값 기준으로 정렬 (아래에서 위로)
    //                //steps = steps.OrderBy(s => s.MinY).ToList();

    //                //// 3. 단 정보 출력 (시각화 제거)
    //                //ed.WriteMessage($"\n총 {steps.Count}개의 단이 감지되었습니다.");

    //                ////2. Brick 폴리라인 영역 그룹화
    //                //List<Polyline> filteredBrickPolys = new List<Polyline>();
    //                //foreach (Polyline pl in brickPolylines)
    //                //{
    //                //    Extents3d ext = pl.Bounds.Value;
    //                //    double polyMinX = ext.MinPoint.X;
    //                //    double polyMinY = ext.MinPoint.Y;

    //                //    //기준점 이상인 경우의 BRICK 폴리라인만 추가
    //                //    if (polyMinX >= minX - tolerance && polyMinY >= minY - tolerance)
    //                //        filteredBrickPolys.Add(pl);
    //                //}

    //                ////Y좌표를 이용하여 통합
    //                //var sortedBrickPolys = filteredBrickPolys.GroupBy(pl => GetYCenter(pl)).ToDictionary(g => g.Key, g => g.ToList());
    //                //if (sortedBrickPolys.Count == 0)
    //                //    return;

    //                //List<Polyline> mergedPolys = new List<Polyline>();
    //                //foreach (var item in sortedBrickPolys)
    //                //{
    //                //    double yLevel = item.Key;
    //                //    List<Polyline> groupedPoly = MergedGroup(item.Value);

    //                //    foreach (var mp in groupedPoly)
    //                //    {
    //                //        Extents3d bounds = mp.Bounds.Value;
    //                //        if (bounds.MinPoint.Y >= minY)
    //                //        {
    //                //            mergedPolys.Add(mp);

    //                //            mp.Color = Color.FromColorIndex(ColorMethod.ByAci, 3);
    //                //            btr.AppendEntity(mp);
    //                //            tr.AddNewlyCreatedDBObject(mp, true);
    //                //        }
    //                //    }
    //                //}

    //                //DrawOuterBoundaryFromRegions(filteredBrickPolys, btr, tr);

    //                ////2. FL 라인
    //                //List<Line> filteredFLLines = new List<Line>();
    //                //foreach (Line fl in flLines)
    //                //{
    //                //    //기준점 Y보다 낮으면 패스
    //                //    if (fl.StartPoint.Y < minY - tolerance || fl.EndPoint.Y < minY - tolerance)
    //                //        continue;
    //                //
    //                //    if (fl.StartPoint.X < minX)
    //                //    {
    //                //        if (fl.EndPoint.X < minX)
    //                //            continue;
    //                //
    //                //        Point3d newStart = new Point3d(minX, fl.StartPoint.Y, fl.StartPoint.Z);
    //                //
    //                //        Line newLine = new Line(newStart, fl.EndPoint);
    //                //
    //                //        newLine.Layer = fl.Layer;
    //                //        filteredFLLines.Add(newLine);
    //                //    }
    //                //    else
    //                //    {
    //                //        filteredFLLines.Add(fl);
    //                //    }
    //                //}

    //                //var sortedFLLines = filteredFLLines.GroupBy(fl => GetYCenter(fl)).ToDictionary(g => g.Key, g => g.ToList());

    //                //List<Line> mergedLines = new List<Line>();
    //                //int lineIndex = 1; // ✅ 추가
    //                //
    //                //foreach (var kv in sortedFLLines.OrderBy(x => x.Key))
    //                //{
    //                //    double yLevel = kv.Key;
    //                //    List<Line> lines = kv.Value;
    //                //
    //                //    var sortedXCoordinates = lines
    //                //        .OrderBy(fl => Math.Min(fl.StartPoint.X, fl.EndPoint.X))
    //                //        .ToList();
    //                //
    //                //    List<(double minX, double maxX)> segments = new();
    //                //    foreach (var line in sortedXCoordinates)
    //                //    {
    //                //        double minx = Math.Min(line.StartPoint.X, line.EndPoint.X);
    //                //        double maxx = Math.Max(line.StartPoint.X, line.EndPoint.X);
    //                //        segments.Add((minx, maxx));
    //                //    }
    //                //
    //                //    List<(double minX, double maxX)> mergedSegments = new();
    //                //    if (segments.Count > 0)
    //                //    {
    //                //        double currentMinx = segments[0].minX;
    //                //        double currentMaxx = segments[0].maxX;
    //                //
    //                //        for (int i = 1; i < segments.Count; i++)
    //                //        {
    //                //            double nextMinx = segments[i].minX;
    //                //            double nextMaxx = segments[i].maxX;
    //                //
    //                //            if (nextMinx <= currentMaxx + tolerance)
    //                //                currentMaxx = Math.Max(currentMaxx, nextMaxx);
    //                //            else
    //                //            {
    //                //                mergedSegments.Add((currentMinx, currentMaxx));
    //                //                currentMinx = nextMinx;
    //                //                currentMaxx = nextMaxx;
    //                //            }
    //                //        }
    //                //
    //                //        mergedSegments.Add((currentMinx, currentMaxx));
    //                //    }
    //                //
    //                //    double z = lines[0].StartPoint.Z; // ✅ Z 유지
    //                //
    //                //    foreach (var segment in mergedSegments)
    //                //    {
    //                //        Point3d startPt = new Point3d(segment.minX, yLevel, z);
    //                //        Point3d endPt = new Point3d(segment.maxX, yLevel, z);
    //                //
    //                //        double localStartX = segment.minX - minX;
    //                //        double localEndX = segment.maxX - minX;
    //                //        double localY = yLevel - minY;
    //                //        double length = segment.maxX - segment.minX;
    //                //
    //                //        Line mergedLine = new Line(startPt, endPt);
    //                //        mergedLine.Layer = lines[0].Layer; // ✅ 수정
    //                //
    //                //        if (length >= tolerance)
    //                //        {
    //                //            lineIndex++;
    //                //        }
    //                //
    //                //        mergedLines.Add(mergedLine);                            
    //                //        btr.AppendEntity(mergedLine);
    //                //        tr.AddNewlyCreatedDBObject(mergedLine, true);
    //                //    }
    //                //}

    //                //// 4. 단별 구간 분석
    //                //ed.WriteMessage("\n\n=== 단별 구간 분석 결과 ===");

    //                //int currentStepNumber = 1;
    //                //foreach (var step in steps)
    //                //{
    //                //    var bricksInStep = mergedPolys.Where(x => IsYOverlap(x, step, tolerance)).ToList();
    //                //    var linesInStep = mergedLines.Where(l => IsYOverlap(l, step, tolerance)).ToList();
    //                //
    //                //    // X 분할점 수집
    //                //    List<double> xPoints = new List<double> { minX };
    //                //
    //                //    foreach (var brick in bricksInStep)
    //                //    {
    //                //        xPoints.Add(brick.Bounds.Value.MinPoint.X);
    //                //        xPoints.Add(brick.Bounds.Value.MaxPoint.X);
    //                //    }
    //                //
    //                //    // step.MaxY에 있는 FL Line만 수집
    //                //    var flLinesAtTop = linesInStep.Where(l =>
    //                //        Math.Abs((l.StartPoint.Y + l.EndPoint.Y) / 2.0 - step.MaxY) <= tolerance
    //                //    ).ToList();
    //                //
    //                //    foreach (var line in flLinesAtTop)
    //                //    {
    //                //        xPoints.Add(Math.Min(line.StartPoint.X, line.EndPoint.X));
    //                //        xPoints.Add(Math.Max(line.StartPoint.X, line.EndPoint.X));
    //                //    }
    //                //
    //                //    // BRICK이 1개인 경우 maxX 추가
    //                //    if (bricksInStep.Count == 1)
    //                //    {
    //                //        xPoints.Add(maxX);
    //                //    }
    //                //
    //                //    xPoints = xPoints.Distinct().OrderBy(x => x).ToList();
    //                //
    //                //    // 구간별 영역 추출 (빈 영역 / BRICK / FL Line 각각 분리)
    //                //    List<SegmentInfo> segments = new List<SegmentInfo>();
    //                //    int brickCount = bricksInStep.Count;
    //                //    double brickMinX = brickCount > 0 ? bricksInStep.Min(b => b.Bounds.Value.MinPoint.X) : 0;
    //                //    double brickMaxX = brickCount > 0 ? bricksInStep.Max(b => b.Bounds.Value.MaxPoint.X) : 0;
    //                //    double brickSpanEnd = brickCount == 1 ? maxX : brickMaxX;
    //                //    bool addBrickPerSegment = brickCount >= 3;
    //                //
    //                //    for (int i = 0; i < xPoints.Count - 1; i++)
    //                //    {
    //                //        double segStartX = xPoints[i];
    //                //        double segEndX = xPoints[i + 1];
    //                //
    //                //        if (Math.Abs(segEndX - segStartX) < tolerance)
    //                //            continue;
    //                //
    //                //        double segCenter = (segStartX + segEndX) / 2.0;
    //                //
    //                //        bool hasBrickObject = bricksInStep.Any(b =>
    //                //        {
    //                //            double bMin = b.Bounds.Value.MinPoint.X;
    //                //            double bMax = b.Bounds.Value.MaxPoint.X;
    //                //            return IsXOverlap(segStartX, segEndX, bMin, bMax, tolerance);
    //                //        });
    //                //
    //                //        bool hasFlTop = flLinesAtTop.Any(l =>
    //                //        {
    //                //            double lMin = Math.Min(l.StartPoint.X, l.EndPoint.X);
    //                //            double lMax = Math.Max(l.StartPoint.X, l.EndPoint.X);
    //                //            return IsXOverlap(segStartX, segEndX, lMin, lMax, tolerance);
    //                //        });
    //                //
    //                //        bool inBrickSpan = brickCount > 0 &&
    //                //                           segCenter >= brickMinX - tolerance &&
    //                //                           segCenter <= brickSpanEnd + tolerance;
    //                //
    //                //        bool isEmpty;
    //                //        if (brickCount >= 3)
    //                //        {
    //                //            // 3개 이상: 빈 영역은 BRICK이 실제로 없는 구간만
    //                //            isEmpty = !hasBrickObject;
    //                //        }
    //                //        else
    //                //        {
    //                //            // 1~2개: BRICK 범위 밖만 빈 영역 (FL 있으면 제외)
    //                //            isEmpty = !inBrickSpan && !hasFlTop;
    //                //        }
    //                //
    //                //        bool isBrickArea = false;
    //                //        if (brickCount == 1)
    //                //        {
    //                //            // BRICK 1개: 시작점부터 끝점까지
    //                //            isBrickArea = inBrickSpan;
    //                //        }
    //                //        else if (brickCount == 2)
    //                //        {
    //                //            // BRICK 2개: 시작 BRICK ~ 끝 BRICK
    //                //            isBrickArea = inBrickSpan;
    //                //        }
    //                //        else if (brickCount >= 3)
    //                //        {
    //                //            // BRICK 3개 이상: BRICK이 실제로 있는 구간만 BRICK
    //                //            isBrickArea = hasBrickObject;
    //                //        }
    //                //
    //                //        if (isEmpty)
    //                //        {
    //                //            segments.Add(new SegmentInfo
    //                //            {
    //                //                StepNumber = currentStepNumber,
    //                //                StartX = segStartX,
    //                //                EndX = segEndX,
    //                //                Length = segEndX - minX,
    //                //                Option = 0,
    //                //                Description = "빈 영역"
    //                //            });
    //                //        }
    //                //
    //                //        if (isBrickArea && addBrickPerSegment)
    //                //        {
    //                //            segments.Add(new SegmentInfo
    //                //            {
    //                //                StepNumber = currentStepNumber,
    //                //                StartX = segStartX,
    //                //                EndX = segEndX,
    //                //                Length = segEndX - segStartX,
    //                //                Option = 1,
    //                //                Description = "BRICK"
    //                //            });
    //                //        }
    //                //
    //                //        // FL Line은 빈/BRICK 구간 생성 이후 별도 패스로 추가
    //                //    }
    //                //
    //                //    if (brickCount > 0 && !addBrickPerSegment)
    //                //    {
    //                //        segments.Add(new SegmentInfo
    //                //        {
    //                //            StepNumber = currentStepNumber,
    //                //            StartX = brickMinX,
    //                //            EndX = brickSpanEnd,
    //                //            Length = brickSpanEnd - brickMinX,
    //                //            Option = 1,
    //                //            Description = "BRICK"
    //                //        });
    //                //    }
    //                //
    //                //    List<SegmentInfo> flSegments = new List<SegmentInfo>();
    //                //    foreach (var line in flLinesAtTop)
    //                //    {
    //                //        double lineMinX = Math.Min(line.StartPoint.X, line.EndPoint.X);
    //                //        double lineMaxX = Math.Max(line.StartPoint.X, line.EndPoint.X);
    //                //
    //                //        double segStartX = lineMinX;
    //                //        double segEndX = lineMaxX;
    //                //
    //                //        if (brickCount > 0)
    //                //        {
    //                //            if (lineMaxX < brickMinX - tolerance || lineMinX > brickSpanEnd + tolerance)
    //                //                continue;
    //                //
    //                //            segStartX = Math.Max(lineMinX, brickMinX);
    //                //            segEndX = Math.Min(lineMaxX, brickSpanEnd);
    //                //        }
    //                //
    //                //        if (segEndX - segStartX < tolerance)
    //                //            continue;
    //                //
    //                //        flSegments.Add(new SegmentInfo
    //                //        {
    //                //            StepNumber = currentStepNumber,
    //                //            StartX = segStartX,
    //                //            EndX = segEndX,
    //                //            L1 = segStartX - minX,
    //                //            L2 = segEndX - segStartX,
    //                //            Option = 2,
    //                //            Description = "FL Line"
    //                //        });
    //                //    }
    //                //
    //                //    segments = segments
    //                //        .OrderBy(s => s.StartX)
    //                //        .ThenBy(s => s.EndX)
    //                //        .ToList();
    //                //
    //                //    flSegments = flSegments
    //                //        .OrderBy(s => s.StartX)
    //                //        .ThenBy(s => s.EndX)
    //                //        .ToList();
    //                //
    //                //    segments.AddRange(flSegments);
    //                //
    //                //    // 결과 출력 및 시각화
    //                //    ed.WriteMessage($"\n{currentStepNumber}단 (Y: {step.MinY:F3} ~ {step.MaxY:F3})");
    //                //    int segNum = 1;
    //                //    foreach (var segment in segments)
    //                //    {
    //                //        segment.SegmentNumber = segNum++;
    //                //
    //                //        if (segment.Option == 0)
    //                //        {
    //                //            ed.WriteMessage(
    //                //                $"\n - {segment.SegmentNumber}구간: {segment.Length:F2}m, Option={segment.Option} ({segment.Description})"
    //                //            );
    //                //        }
    //                //        else if (segment.Option == 1)
    //                //        {
    //                //            ed.WriteMessage(
    //                //                $"\n - {segment.SegmentNumber}구간: {segment.Length:F2}m, Option={segment.Option} ({segment.Description})"
    //                //            );
    //                //        }
    //                //        else if (segment.Option == 2)
    //                //        {
    //                //            ed.WriteMessage(
    //                //                $"\n - {segment.SegmentNumber}구간: L1={segment.L1:F2}m, L2={segment.L2:F2}m, Option={segment.Option} ({segment.Description})"
    //                //            );
    //                //        }
    //                //
    //                //        // 구간별 폴리라인 생성
    //                //        Polyline segmentPoly = new Polyline();
    //                //        segmentPoly.AddVertexAt(0, new Point2d(segment.StartX, step.MinY), 0, 0, 0);
    //                //        segmentPoly.AddVertexAt(1, new Point2d(segment.EndX, step.MinY), 0, 0, 0);
    //                //        segmentPoly.AddVertexAt(2, new Point2d(segment.EndX, step.MaxY), 0, 0, 0);
    //                //        segmentPoly.AddVertexAt(3, new Point2d(segment.StartX, step.MaxY), 0, 0, 0);
    //                //        segmentPoly.Closed = true;
    //                //
    //                //        // Option별 색상 적용
    //                //        if (segment.Option == 0)
    //                //            segmentPoly.Color = Color.FromColorIndex(ColorMethod.ByAci, 8); // 회색 (빈 영역)
    //                //        else if (segment.Option == 1)
    //                //            segmentPoly.Color = Color.FromColorIndex(ColorMethod.ByAci, 3); // 초록색 (BRICK)
    //                //        else if (segment.Option == 2)
    //                //            segmentPoly.Color = Color.FromColorIndex(ColorMethod.ByAci, 2); // 노란색 (FL Line)
    //                //
    //                //        btr.AppendEntity(segmentPoly);
    //                //        tr.AddNewlyCreatedDBObject(segmentPoly, true);
    //                //    }
    //                //
    //                //    currentStepNumber++;
    //                //}

    //                tr.Commit();
    //            }
    //        }
    //    }

    //    private static bool IsFlNumberLayer(string layerName)
    //    {
    //        if (string.IsNullOrEmpty(layerName))
    //            return false;

    //        if (!layerName.StartsWith("FL", StringComparison.Ordinal))
    //            return false;

    //        if (layerName.Length == 2)
    //            return false;

    //        return int.TryParse(layerName.Substring(2), out _);
    //    }

    //    private double GetYCenter(Polyline pl)
    //    {
    //        Extents3d b = pl.Bounds.Value;
    //        return Math.Round((b.MinPoint.Y + b.MaxPoint.Y) / 2.0, 3);
    //    }

    //    private double GetYCenter(Line line)
    //    {
    //        Extents3d b = line.Bounds.Value;
    //        return Math.Round((b.MinPoint.Y + b.MaxPoint.Y) / 2.0, 3);
    //    }

    //    private List<Polyline> SortByX(List<Polyline> polylines)
    //    {
    //        return polylines.OrderBy(pl => pl.Bounds.Value.MinPoint.X).ToList();
    //    }

    //    private Polyline CreateMergedPoly(List<Polyline> polylines)
    //    {
    //        double xmin = polylines.Min(pl => pl.Bounds.Value.MinPoint.X);
    //        double xmax = polylines.Max(pl => pl.Bounds.Value.MaxPoint.X);
    //        double ymin = polylines.Min(pl => pl.Bounds.Value.MinPoint.Y);
    //        double ymax = polylines.Max(pl => pl.Bounds.Value.MaxPoint.Y);

    //        Polyline merged = new Polyline();
    //        merged.AddVertexAt(0, new Point2d(xmin, ymin), 0, 0, 0);
    //        merged.AddVertexAt(1, new Point2d(xmax, ymin), 0, 0, 0);
    //        merged.AddVertexAt(2, new Point2d(xmax, ymax), 0, 0, 0);
    //        merged.AddVertexAt(3, new Point2d(xmin, ymax), 0, 0, 0);
    //        merged.Closed = true;

    //        merged.ColorIndex = 1; // 빨간색으로(원하면 레이어 설정 가능)

    //        return merged;
    //    }

    //    private sealed class OrientedCurveSegment
    //    {
    //        public Curve Curve { get; }
    //        public bool Reverse { get; }

    //        public OrientedCurveSegment(Curve curve, bool reverse)
    //        {
    //            Curve = curve;
    //            Reverse = reverse;
    //        }
    //    }

    //    private void DrawOuterBoundaryFromRegions(List<Polyline> brickPolylines, BlockTableRecord btr, Transaction tr)
    //    {
    //        const double tolerance = 1e-6;
    //        List<Region> seedRegions = CreateRegionsFromPolylines(brickPolylines);
    //        if (seedRegions.Count == 0)
    //            return;

    //        List<Region> unionRegions = UnionTouchingRegions(seedRegions);
    //        if (unionRegions.Count == 0)
    //            return;

    //        Region target = unionRegions
    //            .OrderByDescending(GetSafeRegionArea)
    //            .FirstOrDefault();

    //        if (target == null)
    //        {
    //            DisposeRegions(unionRegions);
    //            return;
    //        }

    //        List<Curve> explodedCurves = ExplodeRegionCurves(target);
    //        List<List<OrientedCurveSegment>> loops = BuildClosedLoops(explodedCurves, tolerance);
    //        List<OrientedCurveSegment> outerLoop = loops
    //            .OrderByDescending(l => Math.Abs(GetLoopArea(l)))
    //            .FirstOrDefault();

    //        if (outerLoop != null)
    //        {
    //            foreach (OrientedCurveSegment segment in outerLoop)
    //            {
    //                Entity boundaryEntity = CloneSegmentCurve(segment);
    //                boundaryEntity.Color = Color.FromColorIndex(ColorMethod.ByAci, 1);
    //                btr.AppendEntity(boundaryEntity);
    //                tr.AddNewlyCreatedDBObject(boundaryEntity, true);
    //            }
    //        }
    //        else
    //        {
    //            foreach (Curve curve in explodedCurves)
    //            {
    //                Entity boundaryEntity = (Entity)curve.Clone();
    //                boundaryEntity.Color = Color.FromColorIndex(ColorMethod.ByAci, 1);
    //                btr.AppendEntity(boundaryEntity);
    //                tr.AddNewlyCreatedDBObject(boundaryEntity, true);
    //            }
    //        }

    //        DisposeCurves(explodedCurves);
    //        DisposeRegions(unionRegions);
    //    }

    //    private static List<Region> CreateRegionsFromPolylines(IEnumerable<Polyline> polylines)
    //    {
    //        List<Region> regions = new List<Region>();

    //        foreach (Polyline source in polylines)
    //        {
    //            if (source == null || !source.Closed || source.NumberOfVertices < 3)
    //                continue;

    //            using (Polyline copy = (Polyline)source.Clone())
    //            {
    //                DBObjectCollection curves = new DBObjectCollection();
    //                curves.Add(copy);

    //                DBObjectCollection created = Region.CreateFromCurves(curves);
    //                foreach (DBObject obj in created)
    //                {
    //                    if (obj is Region region)
    //                        regions.Add(region);
    //                    else
    //                        obj.Dispose();
    //                }
    //            }
    //        }

    //        return regions;
    //    }

    //    private static List<Region> UnionTouchingRegions(List<Region> sourceRegions)
    //    {
    //        List<Region> merged = new List<Region>();

    //        foreach (Region candidate in sourceRegions)
    //        {
    //            bool combined = false;
    //            for (int i = 0; i < merged.Count; i++)
    //            {
    //                try
    //                {
    //                    merged[i].BooleanOperation(BooleanOperationType.BoolUnite, candidate);
    //                    combined = true;
    //                    break;
    //                }
    //                catch
    //                {
    //                }
    //            }

    //            if (combined)
    //                candidate.Dispose();
    //            else
    //                merged.Add(candidate);
    //        }

    //        return merged;
    //    }

    //    private static double GetSafeRegionArea(Region region)
    //    {
    //        try
    //        {
    //            return region.Area;
    //        }
    //        catch
    //        {
    //            return 0.0;
    //        }
    //    }

    //    private static List<Curve> ExplodeRegionCurves(Region region)
    //    {
    //        DBObjectCollection exploded = new DBObjectCollection();
    //        List<Curve> curves = new List<Curve>();

    //        region.Explode(exploded);
    //        foreach (DBObject obj in exploded)
    //        {
    //            if (obj is Curve curve)
    //                curves.Add(curve);
    //            else
    //                obj.Dispose();
    //        }

    //        return curves;
    //    }

    //    private static List<List<OrientedCurveSegment>> BuildClosedLoops(List<Curve> curves, double tolerance)
    //    {
    //        List<List<OrientedCurveSegment>> loops = new List<List<OrientedCurveSegment>>();
    //        HashSet<int> unused = new HashSet<int>(Enumerable.Range(0, curves.Count));

    //        while (unused.Count > 0)
    //        {
    //            int seedIndex = unused.First();
    //            unused.Remove(seedIndex);

    //            if (!TryGetCurveEndPoint(curves[seedIndex], true, out Point2d loopStart) ||
    //                !TryGetCurveEndPoint(curves[seedIndex], false, out Point2d currentEnd))
    //                continue;

    //            List<OrientedCurveSegment> loop = new List<OrientedCurveSegment>
    //            {
    //                new OrientedCurveSegment(curves[seedIndex], false)
    //            };

    //            bool closed = false;
    //            int guard = curves.Count * 2;

    //            while (guard-- > 0)
    //            {
    //                if (PointsEqual(currentEnd, loopStart, tolerance))
    //                {
    //                    closed = true;
    //                    break;
    //                }

    //                int nextIndex = -1;
    //                bool reverse = false;
    //                Point2d nextEnd = default;

    //                foreach (int idx in unused)
    //                {
    //                    if (!TryGetCurveEndPoint(curves[idx], true, out Point2d start) ||
    //                        !TryGetCurveEndPoint(curves[idx], false, out Point2d end))
    //                        continue;

    //                    if (PointsEqual(start, currentEnd, tolerance))
    //                    {
    //                        nextIndex = idx;
    //                        reverse = false;
    //                        nextEnd = end;
    //                        break;
    //                    }

    //                    if (PointsEqual(end, currentEnd, tolerance))
    //                    {
    //                        nextIndex = idx;
    //                        reverse = true;
    //                        nextEnd = start;
    //                        break;
    //                    }
    //                }

    //                if (nextIndex < 0)
    //                    break;

    //                loop.Add(new OrientedCurveSegment(curves[nextIndex], reverse));
    //                unused.Remove(nextIndex);
    //                currentEnd = nextEnd;
    //            }

    //            if (closed && loop.Count >= 3)
    //                loops.Add(loop);
    //        }

    //        return loops;
    //    }

    //    private static bool TryGetCurveEndPoint(Curve curve, bool start, out Point2d point)
    //    {
    //        try
    //        {
    //            Point3d p = start ? curve.StartPoint : curve.EndPoint;
    //            point = new Point2d(p.X, p.Y);
    //            return true;
    //        }
    //        catch
    //        {
    //            point = default;
    //            return false;
    //        }
    //    }

    //    private static Point2d GetOrientedStartPoint(OrientedCurveSegment segment)
    //    {
    //        TryGetCurveEndPoint(segment.Curve, !segment.Reverse, out Point2d start);
    //        return start;
    //    }

    //    private static Point2d GetOrientedEndPoint(OrientedCurveSegment segment)
    //    {
    //        TryGetCurveEndPoint(segment.Curve, segment.Reverse, out Point2d end);
    //        return end;
    //    }

    //    private static double GetLoopArea(List<OrientedCurveSegment> loop)
    //    {
    //        if (loop == null || loop.Count < 3)
    //            return 0.0;

    //        List<Point2d> points = new List<Point2d> { GetOrientedStartPoint(loop[0]) };
    //        foreach (OrientedCurveSegment segment in loop)
    //            points.Add(GetOrientedEndPoint(segment));

    //        if (points.Count < 4)
    //            return 0.0;

    //        double area2 = 0.0;
    //        for (int i = 0; i < points.Count - 1; i++)
    //            area2 += points[i].X * points[i + 1].Y - points[i + 1].X * points[i].Y;

    //        return area2 * 0.5;
    //    }

    //    private static Entity CloneSegmentCurve(OrientedCurveSegment segment)
    //    {
    //        Curve clone = (Curve)segment.Curve.Clone();
    //        if (segment.Reverse)
    //            clone.ReverseCurve();
    //        return (Entity)clone;
    //    }

    //    private static void DisposeCurves(IEnumerable<Curve> curves)
    //    {
    //        foreach (Curve curve in curves)
    //            curve.Dispose();
    //    }

    //    private static void DisposeRegions(IEnumerable<Region> regions)
    //    {
    //        foreach (Region region in regions)
    //            region.Dispose();
    //    }

    //    private List<Point2d> GetConcaveHull(List<Point2d> points, bool allowConvexFallback = true)
    //    {
    //        const double tolerance = 1e-6;
    //        List<Point2d> distinct = DistinctPoints(points, tolerance);

    //        if (distinct.Count <= 2)
    //            return distinct;

    //        int maxK = Math.Max(3, distinct.Count - 1);
    //        int k = Math.Min(3, maxK);

    //        while (k <= maxK)
    //        {
    //            List<Point2d> hull = BuildConcaveHull(distinct, k, tolerance);
    //            if (hull != null && hull.Count >= 3 && AllPointsInside(distinct, hull, tolerance))
    //                return RefineHullWithPoints(hull, distinct, tolerance);
    //            k++;
    //        }

    //        if (!allowConvexFallback)
    //            return new List<Point2d>();

    //        List<Point2d> convex = BuildConvexHull(distinct);
    //        return convex.Count >= 3 ? RefineHullWithPoints(convex, distinct, tolerance) : convex;
    //    }

    //    private static List<Point2d> BuildConcaveHull(List<Point2d> points, int k, double tolerance)
    //    {
    //        if (points.Count < 3)
    //            return new List<Point2d>(points);

    //        List<Point2d> remaining = new List<Point2d>(points);
    //        Point2d start = GetLowestPoint(remaining);
    //        RemovePoint(remaining, start, tolerance);

    //        List<Point2d> hull = new List<Point2d> { start };
    //        Point2d current = start;
    //        Point2d previous = new Point2d(start.X - 1.0, start.Y);

    //        int step = 0;
    //        int maxSteps = points.Count * 2;

    //        while (step < maxSteps)
    //        {
    //            step++;

    //            List<Point2d> neighbors = GetKNearest(remaining, current, k);
    //            if (hull.Count >= 3)
    //                neighbors.Add(start);

    //            if (neighbors.Count == 0)
    //                return null;

    //            List<Point2d> ordered = neighbors
    //                .OrderBy(p => Angle(previous, current, p))
    //                .ToList();

    //            bool found = false;
    //            Point2d next = new Point2d();
    //            foreach (var candidate in ordered)
    //            {
    //                if (PointsEqual(candidate, current, tolerance))
    //                    continue;

    //                if (IntersectsAny(hull, current, candidate, tolerance))
    //                    continue;

    //                next = candidate;
    //                found = true;
    //                break;
    //            }

    //            if (!found)
    //                return null;

    //            if (PointsEqual(next, start, tolerance))
    //                return hull;

    //            hull.Add(next);
    //            RemovePoint(remaining, next, tolerance);
    //            previous = current;
    //            current = next;

    //            if (remaining.Count == 0)
    //                return hull;
    //        }

    //        return null;
    //    }

    //    private static List<Point2d> BuildConvexHull(List<Point2d> points)
    //    {
    //        const double eps = 1e-9;

    //        List<Point2d> sorted = points
    //            .OrderBy(p => p.X)
    //            .ThenBy(p => p.Y)
    //            .ToList();

    //        // Remove exact duplicates after sorting.
    //        List<Point2d> unique = new List<Point2d>();
    //        foreach (Point2d p in sorted)
    //        {
    //            if (unique.Count == 0 || !PointsEqual(unique[unique.Count - 1], p, eps))
    //                unique.Add(p);
    //        }

    //        if (unique.Count <= 2)
    //            return unique;

    //        List<Point2d> lower = new List<Point2d>();
    //        foreach (Point2d p in unique)
    //        {
    //            // Keep collinear boundary points by removing only strict clockwise turns.
    //            while (lower.Count >= 2 && Cross(lower[lower.Count - 2], lower[lower.Count - 1], p) < -eps)
    //                lower.RemoveAt(lower.Count - 1);
    //            lower.Add(p);
    //        }

    //        List<Point2d> upper = new List<Point2d>();
    //        for (int i = unique.Count - 1; i >= 0; i--)
    //        {
    //            Point2d p = unique[i];
    //            while (upper.Count >= 2 && Cross(upper[upper.Count - 2], upper[upper.Count - 1], p) < -eps)
    //                upper.RemoveAt(upper.Count - 1);
    //            upper.Add(p);
    //        }

    //        lower.RemoveAt(lower.Count - 1);
    //        upper.RemoveAt(upper.Count - 1);

    //        List<Point2d> hull = new List<Point2d>(lower.Count + upper.Count);
    //        hull.AddRange(lower);
    //        hull.AddRange(upper);

    //        // De-duplicate seam points if they appeared from both chains.
    //        List<Point2d> compact = new List<Point2d>();
    //        foreach (Point2d p in hull)
    //        {
    //            if (compact.Count == 0 || !PointsEqual(compact[compact.Count - 1], p, eps))
    //                compact.Add(p);
    //        }

    //        if (compact.Count > 1 && PointsEqual(compact[0], compact[compact.Count - 1], eps))
    //            compact.RemoveAt(compact.Count - 1);

    //        return compact;
    //    }

    //    private static List<Point2d> RefineHullWithPoints(List<Point2d> hull, List<Point2d> points, double tolerance)
    //    {
    //        if (hull.Count < 3)
    //            return hull;

    //        List<Point2d> remaining = points.Where(p => !IsPointOnHull(p, hull, tolerance)).ToList();
    //        int guard = 0;
    //        int maxGuard = points.Count * 5;

    //        while (remaining.Count > 0 && guard < maxGuard)
    //        {
    //            guard++;

    //            int bestPointIndex = -1;
    //            int bestEdgeIndex = -1;
    //            double bestDistanceSq = -1.0;

    //            for (int i = 0; i < remaining.Count; i++)
    //            {
    //                Point2d point = remaining[i];
    //                int edgeIndex;
    //                double distanceSq = DistanceToNearestEdgeSquared(point, hull, out edgeIndex);

    //                if (distanceSq > bestDistanceSq && CanInsertPoint(hull, edgeIndex, point, tolerance))
    //                {
    //                    bestDistanceSq = distanceSq;
    //                    bestPointIndex = i;
    //                    bestEdgeIndex = edgeIndex;
    //                }
    //            }

    //            if (bestPointIndex < 0)
    //                break;

    //            hull.Insert(bestEdgeIndex + 1, remaining[bestPointIndex]);
    //            remaining = points.Where(p => !IsPointOnHull(p, hull, tolerance)).ToList();
    //        }

    //        return hull;
    //    }

    //    private static bool IsPointOnHull(Point2d point, List<Point2d> hull, double tolerance)
    //    {
    //        for (int i = 0; i < hull.Count; i++)
    //        {
    //            if (PointsEqual(point, hull[i], tolerance))
    //                return true;
    //        }

    //        for (int i = 0; i < hull.Count; i++)
    //        {
    //            Point2d a = hull[i];
    //            Point2d b = hull[(i + 1) % hull.Count];
    //            if (OnSegment(a, b, point, tolerance))
    //                return true;
    //        }

    //        return false;
    //    }

    //    private static double DistanceToNearestEdgeSquared(Point2d point, List<Point2d> hull, out int edgeIndex)
    //    {
    //        double bestDistanceSq = double.MaxValue;
    //        edgeIndex = 0;

    //        for (int i = 0; i < hull.Count; i++)
    //        {
    //            Point2d a = hull[i];
    //            Point2d b = hull[(i + 1) % hull.Count];
    //            double distanceSq = DistancePointToSegmentSquared(point, a, b);
    //            if (distanceSq < bestDistanceSq)
    //            {
    //                bestDistanceSq = distanceSq;
    //                edgeIndex = i;
    //            }
    //        }

    //        return bestDistanceSq;
    //    }

    //    private static double DistancePointToSegmentSquared(Point2d p, Point2d a, Point2d b)
    //    {
    //        double dx = b.X - a.X;
    //        double dy = b.Y - a.Y;
    //        double lengthSq = dx * dx + dy * dy;

    //        if (lengthSq <= 1e-12)
    //            return DistanceSquared(p, a);

    //        double t = ((p.X - a.X) * dx + (p.Y - a.Y) * dy) / lengthSq;
    //        if (t < 0)
    //            t = 0;
    //        else if (t > 1)
    //            t = 1;

    //        double projX = a.X + t * dx;
    //        double projY = a.Y + t * dy;
    //        double px = p.X - projX;
    //        double py = p.Y - projY;
    //        return px * px + py * py;
    //    }

    //    private static bool CanInsertPoint(List<Point2d> hull, int edgeIndex, Point2d point, double tolerance)
    //    {
    //        int nextIndex = (edgeIndex + 1) % hull.Count;
    //        Point2d a = hull[edgeIndex];
    //        Point2d b = hull[nextIndex];

    //        for (int i = 0; i < hull.Count; i++)
    //        {
    //            int j = (i + 1) % hull.Count;
    //            if (i == edgeIndex || j == edgeIndex || i == nextIndex || j == nextIndex)
    //                continue;

    //            Point2d c = hull[i];
    //            Point2d d = hull[j];

    //            if (SegmentsIntersect(c, d, a, point, tolerance))
    //                return false;
    //            if (SegmentsIntersect(c, d, point, b, tolerance))
    //                return false;
    //        }

    //        return true;
    //    }

    //    private static List<Point2d> GetKNearest(List<Point2d> points, Point2d current, int k)
    //    {
    //        if (points.Count == 0)
    //            return new List<Point2d>();

    //        return points
    //            .OrderBy(p => DistanceSquared(p, current))
    //            .Take(Math.Min(k, points.Count))
    //            .ToList();
    //    }

    //    private static double DistanceSquared(Point2d a, Point2d b)
    //    {
    //        double dx = a.X - b.X;
    //        double dy = a.Y - b.Y;
    //        return dx * dx + dy * dy;
    //    }

    //    private static double Angle(Point2d previous, Point2d current, Point2d candidate)
    //    {
    //        double angle1 = Math.Atan2(current.Y - previous.Y, current.X - previous.X);
    //        double angle2 = Math.Atan2(candidate.Y - current.Y, candidate.X - current.X);
    //        double diff = angle2 - angle1;
    //        if (diff < 0)
    //            diff += Math.PI * 2.0;
    //        return diff;
    //    }

    //    private static bool IntersectsAny(List<Point2d> hull, Point2d current, Point2d candidate, double tolerance)
    //    {
    //        if (hull.Count < 2)
    //            return false;

    //        for (int i = 1; i < hull.Count; i++)
    //        {
    //            Point2d a = hull[i - 1];
    //            Point2d b = hull[i];

    //            if (PointsEqual(a, current, tolerance) || PointsEqual(b, current, tolerance) ||
    //                PointsEqual(a, candidate, tolerance) || PointsEqual(b, candidate, tolerance))
    //                continue;

    //            if (SegmentsIntersect(a, b, current, candidate, tolerance))
    //                return true;
    //        }

    //        return false;
    //    }

    //    private static bool SegmentsIntersect(Point2d p1, Point2d p2, Point2d q1, Point2d q2, double tolerance)
    //    {
    //        double o1 = Cross(p1, p2, q1);
    //        double o2 = Cross(p1, p2, q2);
    //        double o3 = Cross(q1, q2, p1);
    //        double o4 = Cross(q1, q2, p2);

    //        if (Math.Abs(o1) <= tolerance && OnSegment(p1, p2, q1, tolerance))
    //            return true;
    //        if (Math.Abs(o2) <= tolerance && OnSegment(p1, p2, q2, tolerance))
    //            return true;
    //        if (Math.Abs(o3) <= tolerance && OnSegment(q1, q2, p1, tolerance))
    //            return true;
    //        if (Math.Abs(o4) <= tolerance && OnSegment(q1, q2, p2, tolerance))
    //            return true;

    //        bool intersect = (o1 > tolerance && o2 < -tolerance || o1 < -tolerance && o2 > tolerance) &&
    //                         (o3 > tolerance && o4 < -tolerance || o3 < -tolerance && o4 > tolerance);
    //        return intersect;
    //    }

    //    private static bool OnSegment(Point2d a, Point2d b, Point2d p, double tolerance)
    //    {
    //        if (Math.Abs(Cross(a, b, p)) > tolerance)
    //            return false;

    //        return p.X >= Math.Min(a.X, b.X) - tolerance &&
    //               p.X <= Math.Max(a.X, b.X) + tolerance &&
    //               p.Y >= Math.Min(a.Y, b.Y) - tolerance &&
    //               p.Y <= Math.Max(a.Y, b.Y) + tolerance;
    //    }

    //    private static bool AllPointsInside(List<Point2d> points, List<Point2d> polygon, double tolerance)
    //    {
    //        foreach (var p in points)
    //        {
    //            if (!IsPointInPolygon(p, polygon, tolerance))
    //                return false;
    //        }

    //        return true;
    //    }

    //    private static bool IsPointInPolygon(Point2d p, List<Point2d> polygon, double tolerance)
    //    {
    //        int count = polygon.Count;
    //        bool inside = false;

    //        for (int i = 0, j = count - 1; i < count; j = i++)
    //        {
    //            Point2d a = polygon[j];
    //            Point2d b = polygon[i];

    //            if (IsPointOnSegment(p, a, b, tolerance))
    //                return true;

    //            bool intersect = ((a.Y > p.Y) != (b.Y > p.Y)) &&
    //                             (p.X < (b.X - a.X) * (p.Y - a.Y) / (b.Y - a.Y) + a.X);
    //            if (intersect)
    //                inside = !inside;
    //        }

    //        return inside;
    //    }

    //    private static bool IsPointOnSegment(Point2d p, Point2d a, Point2d b, double tolerance)
    //    {
    //        return OnSegment(a, b, p, tolerance);
    //    }

    //    private static Point2d GetLowestPoint(List<Point2d> points)
    //    {
    //        return points
    //            .OrderBy(p => p.Y)
    //            .ThenBy(p => p.X)
    //            .First();
    //    }

    //    private static List<Point2d> DistinctPoints(List<Point2d> points, double tolerance)
    //    {
    //        List<Point2d> distinct = new List<Point2d>();
    //        foreach (var p in points)
    //        {
    //            if (!distinct.Any(d => PointsEqual(d, p, tolerance)))
    //                distinct.Add(p);
    //        }

    //        return distinct;
    //    }

    //    private static bool PointsEqual(Point2d a, Point2d b, double tolerance)
    //    {
    //        return Math.Abs(a.X - b.X) <= tolerance && Math.Abs(a.Y - b.Y) <= tolerance;
    //    }

    //    private static void RemovePoint(List<Point2d> points, Point2d target, double tolerance)
    //    {
    //        int index = points.FindIndex(p => PointsEqual(p, target, tolerance));
    //        if (index >= 0)
    //            points.RemoveAt(index);
    //    }

    //    private static double Cross(Point2d o, Point2d a, Point2d b)
    //    {
    //        return (a.X - o.X) * (b.Y - o.Y) - (a.Y - o.Y) * (b.X - o.X);
    //    }

    //    private List<Polyline> MergedGroup(List<Polyline> polylines)
    //    {
    //        var sorted = SortByX(polylines);
    //        List<List<Polyline>> mergedSets = new List<List<Polyline>>();

    //        List<Polyline> cur = new List<Polyline>() { sorted[0] };

    //        for (int i = 1; i < sorted.Count; i++)
    //        {
    //            var prev = sorted[i - 1];
    //            var next = sorted[i];

    //            double prevXmax = prev.Bounds.Value.MaxPoint.X;
    //            double nextXmin = next.Bounds.Value.MinPoint.X;

    //            // 이어지거나 거의 touching한 경우
    //            if (Math.Abs(prevXmax - nextXmin) < 1e-3)
    //            {
    //                cur.Add(next);
    //            }
    //            else
    //            {
    //                mergedSets.Add(cur);
    //                cur = new List<Polyline>() { next };
    //            }
    //        }

    //        mergedSets.Add(cur);

    //        // 최종 Polyline 생성
    //        List<Polyline> finalMerged = new List<Polyline>();
    //        foreach (var g in mergedSets)
    //            finalMerged.Add(CreateMergedPoly(g));

    //        return finalMerged;
    //    }

    //    private bool IsYOverlap(Polyline poly, StepInfo step, double tolerance)
    //    {
    //        double polyMinY = poly.Bounds.Value.MinPoint.Y;
    //        double polyMaxY = poly.Bounds.Value.MaxPoint.Y;
    //        //return !(polyMaxY < step.MinY - tolerance || polyMinY > step.MaxY + tolerance);
    //        return Math.Abs(polyMinY - step.MinY) <= tolerance && Math.Abs(polyMaxY - step.MaxY) <= tolerance;
    //    }

    //    private bool IsYOverlap(Line line, StepInfo step, double tolerance)
    //    {
    //        double lineY = (line.StartPoint.Y + line.EndPoint.Y) / 2.0;
    //        return lineY >= step.MinY - tolerance && lineY <= step.MaxY + tolerance;
    //    }

    //    private bool IsXOverlap(double seg1Start, double seg1End, double seg2Start, double seg2End, double tolerance)
    //    {
    //        // 구간의 중심점이 객체 범위 내에 있는지 확인
    //        double segCenter = (seg1Start + seg1End) / 2.0;
    //        return segCenter >= seg2Start - tolerance && segCenter <= seg2End + tolerance;
    //    }

    //    private int DetermineOption(double segStartX, double segEndX, List<Polyline> bricks, List<Line> lines, double tolerance)
    //    {
    //        // BRICK 영역 판정: 각 BRICK과 중심점 기준으로 겹침 확인
    //        foreach (var brick in bricks)
    //        {
    //            double brickMinX = brick.Bounds.Value.MinPoint.X;
    //            double brickMaxX = brick.Bounds.Value.MaxPoint.X;
    //            if (IsXOverlap(segStartX, segEndX, brickMinX, brickMaxX, tolerance))
    //                return 1;
    //        }

    //        // FL 영역 판정: FL Line과 중심점 기준으로 겹침 확인
    //        foreach (var line in lines)
    //        {
    //            double lineMinX = Math.Min(line.StartPoint.X, line.EndPoint.X);
    //            double lineMaxX = Math.Max(line.StartPoint.X, line.EndPoint.X);
    //            if (IsXOverlap(segStartX, segEndX, lineMinX, lineMaxX, tolerance))
    //                return 2;
    //        }

    //        return 0;
    //    }

    //    private List<SegmentInfo> MergeConsecutiveSegments(List<SegmentInfo> segments)
    //    {
    //        if (segments.Count == 0)
    //            return segments;

    //        List<SegmentInfo> merged = new List<SegmentInfo>();
    //        SegmentInfo current = new SegmentInfo
    //        {
    //            StepNumber = segments[0].StepNumber,
    //            SegmentNumber = 1,
    //            StartX = segments[0].StartX,
    //            EndX = segments[0].EndX,
    //            Length = segments[0].Length,
    //            Option = segments[0].Option,
    //            Description = segments[0].Description
    //        };

    //        for (int i = 1; i < segments.Count; i++)
    //        {
    //            if (segments[i].Option == current.Option)
    //            {
    //                current.EndX = segments[i].EndX;
    //                current.Length = current.EndX - current.StartX;
    //            }
    //            else
    //            {
    //                merged.Add(current);
    //                current = new SegmentInfo
    //                {
    //                    StepNumber = segments[i].StepNumber,
    //                    SegmentNumber = merged.Count + 1,
    //                    StartX = segments[i].StartX,
    //                    EndX = segments[i].EndX,
    //                    Length = segments[i].Length,
    //                    Option = segments[i].Option,
    //                    Description = segments[i].Description
    //                };
    //            }
    //        }
    //        merged.Add(current);

    //        for (int i = 0; i < merged.Count; i++)
    //            merged[i].SegmentNumber = i + 1;

    //        return merged;
    //    }

    //    private void CollectEdgesFromBrick(Polyline pl, Dictionary<string, EdgeInfo> globalEdgeMap)
    //    {
    //        int n = pl.NumberOfVertices;

    //        for (int i = 0; i < n; i++)
    //        {
    //            Point2d p1 = Normalize(pl.GetPoint2dAt(i));
    //            Point2d p2 = Normalize(pl.GetPoint2dAt((i + 1) % n));

    //            string key = MakeEdgeKey(p1, p2);

    //            if (globalEdgeMap.TryGetValue(key, out var info))
    //            {
    //                info.Count++;
    //            }
    //            else
    //            {
    //                globalEdgeMap[key] = new EdgeInfo
    //                {
    //                    A = p1,
    //                    B = p2,
    //                    Count = 1
    //                };
    //            }
    //        }
    //    }


    //    private string MakeEdgeKey(Point2d p1, Point2d p2, double TOL = 1e-4)
    //    {
    //        // 방향 통일
    //        if (p1.X > p2.X || (Math.Abs(p1.X - p2.X) < TOL && p1.Y > p2.Y))
    //            (p1, p2) = (p2, p1);

    //        return $"{p1.X:F4},{p1.Y:F4}-{p2.X:F4},{p2.Y:F4}";
    //    }

    //    private Point2d Normalize(Point2d p, double TOL = 1e-4)
    //    {
    //        return new Point2d(Math.Round(p.X / TOL) * TOL, Math.Round(p.Y / TOL) * TOL);
    //    }

    //    private List<Polyline> BuildPolylinesFromEdges(List<(Point2d A, Point2d B)> edges)
    //    {
    //        List<Polyline> result = new();
    //        var remaining = new List<(Point2d A, Point2d B)>(edges);

    //        while (remaining.Count > 0)
    //        {
    //            // 1) 하나의 루프 시작
    //            var startEdge = remaining[0];
    //            remaining.RemoveAt(0);

    //            List<Point2d> loop = new();
    //            loop.Add(startEdge.A);
    //            loop.Add(startEdge.B);

    //            Point2d current = startEdge.B;

    //            // 2) 계속 이어붙이기
    //            while (true)
    //            {
    //                int idx = remaining.FindIndex(e =>
    //                    IsSame(e.A, current) || IsSame(e.B, current));

    //                if (idx < 0)
    //                    break;

    //                var next = remaining[idx];
    //                remaining.RemoveAt(idx);

    //                Point2d nextPt = IsSame(next.A, current)
    //                    ? next.B
    //                    : next.A;

    //                // 폐합 직전 중복 방지
    //                if (!IsSame(loop[0], nextPt))
    //                    loop.Add(nextPt);

    //                current = nextPt;
    //            }

    //            // 3) Polyline 생성
    //            Polyline pl = new Polyline();
    //            for (int i = 0; i < loop.Count; i++)
    //                pl.AddVertexAt(i, loop[i], 0, 0, 0);

    //            pl.Color = Color.FromColorIndex(ColorMethod.ByAci, 3);
    //            pl.Closed = true;
    //            result.Add(pl);
    //        }

    //        return result;
    //    }

    //    private bool IsSame(Point2d a, Point2d b, double TOL = 1e-4)
    //    {
    //        return a.IsEqualTo(b, new Tolerance(TOL, TOL));
    //    }

    //    private readonly struct TriangleIndex
    //    {
    //        public int A { get; }
    //        public int B { get; }
    //        public int C { get; }

    //        public TriangleIndex(int a, int b, int c)
    //        {
    //            A = a;
    //            B = b;
    //            C = c;
    //        }
    //    }

    //    private void DrawOuterBoundaryFromConvexHull(List<Polyline> brickPolylines, BlockTableRecord btr, Transaction tr)
    //    {
    //        const double tolerance = 1e-6;

    //        List<Point2d> allPoints = new List<Point2d>();
    //        foreach (Polyline pl in brickPolylines)
    //        {
    //            if (pl == null || pl.NumberOfVertices < 3)
    //                continue;

    //            for (int i = 0; i < pl.NumberOfVertices; i++)
    //                allPoints.Add(pl.GetPoint2dAt(i));
    //        }

    //        List<Point2d> points = DistinctPoints(allPoints, tolerance);
    //        if (points.Count < 3)
    //            return;

    //        List<Point2d> hull = BuildConvexHull(points);
    //        if (hull.Count < 3)
    //            return;

    //        Polyline boundary = new Polyline();
    //        for (int i = 0; i < hull.Count; i++)
    //            boundary.AddVertexAt(i, hull[i], 0, 0, 0);

    //        boundary.Closed = true;
    //        boundary.Color = Color.FromColorIndex(ColorMethod.ByAci, 1);
    //        btr.AppendEntity(boundary);
    //        tr.AddNewlyCreatedDBObject(boundary, true);
    //    }

    //    private void DrawOuterBoundaryFromAlphaShape(List<Polyline> brickPolylines, BlockTableRecord btr, Transaction tr)
    //    {
    //        const double tolerance = 1e-6;

    //        List<Point2d> allPoints = new List<Point2d>();
    //        foreach (Polyline pl in brickPolylines)
    //        {
    //            if (pl == null || pl.NumberOfVertices < 3)
    //                continue;

    //            for (int i = 0; i < pl.NumberOfVertices; i++)
    //                allPoints.Add(pl.GetPoint2dAt(i));
    //        }

    //        List<Point2d> points = DistinctPoints(allPoints, tolerance);
    //        if (points.Count < 3)
    //            return;

    //        double alphaRadius = EstimateAlphaRadius(points, tolerance);
    //        List<(Point2d A, Point2d B)> boundaryEdges = BuildAlphaBoundaryEdges(points, alphaRadius, tolerance);
    //        if (boundaryEdges.Count == 0)
    //            return;

    //        List<Polyline> loops = BuildPolylinesFromEdges(boundaryEdges);
    //        if (loops.Count == 0)
    //            return;

    //        Polyline outer = loops
    //            .OrderByDescending(GetAbsAreaSafe)
    //            .FirstOrDefault();

    //        if (outer == null)
    //        {
    //            foreach (Polyline loop in loops)
    //                loop.Dispose();
    //            return;
    //        }

    //        outer.Color = Color.FromColorIndex(ColorMethod.ByAci, 3);
    //        btr.AppendEntity(outer);
    //        tr.AddNewlyCreatedDBObject(outer, true);

    //        foreach (Polyline loop in loops)
    //        {
    //            if (!object.ReferenceEquals(loop, outer))
    //                loop.Dispose();
    //        }
    //    }

    //    private static double EstimateAlphaRadius(List<Point2d> points, double tolerance)
    //    {
    //        List<double> nearest = new List<double>(points.Count);
    //        for (int i = 0; i < points.Count; i++)
    //        {
    //            double best = double.MaxValue;
    //            for (int j = 0; j < points.Count; j++)
    //            {
    //                if (i == j)
    //                    continue;

    //                double d2 = DistanceSquared(points[i], points[j]);
    //                if (d2 < best)
    //                    best = d2;
    //            }

    //            if (best < double.MaxValue)
    //                nearest.Add(Math.Sqrt(best));
    //        }

    //        if (nearest.Count == 0)
    //            return 1.0;

    //        nearest.Sort();
    //        double median = nearest[nearest.Count / 2];
    //        double alpha = median * 3;

    //        if (alpha <= tolerance)
    //        {
    //            double minX = points.Min(p => p.X);
    //            double minY = points.Min(p => p.Y);
    //            double maxX = points.Max(p => p.X);
    //            double maxY = points.Max(p => p.Y);
    //            double diagonal = Math.Sqrt((maxX - minX) * (maxX - minX) + (maxY - minY) * (maxY - minY));
    //            alpha = Math.Max(diagonal * 0.05, tolerance * 10.0);
    //        }

    //        return alpha;
    //    }

    //    private static List<(Point2d A, Point2d B)> BuildAlphaBoundaryEdges(List<Point2d> points, double alphaRadius, double tolerance)
    //    {
    //        List<TriangleIndex> triangles = BuildDelaunayTriangles(points, tolerance);
    //        if (triangles.Count == 0)
    //            return new List<(Point2d A, Point2d B)>();

    //        Dictionary<(int U, int V), int> edgeUse = new Dictionary<(int U, int V), int>();
    //        foreach (TriangleIndex tri in triangles)
    //        {
    //            Point2d a = points[tri.A];
    //            Point2d b = points[tri.B];
    //            Point2d c = points[tri.C];

    //            if (!TryGetCircumradius(a, b, c, out double radius))
    //                continue;

    //            if (radius > alphaRadius + tolerance)
    //                continue;

    //            AddIndexedEdge(edgeUse, tri.A, tri.B);
    //            AddIndexedEdge(edgeUse, tri.B, tri.C);
    //            AddIndexedEdge(edgeUse, tri.C, tri.A);
    //        }

    //        List<(Point2d A, Point2d B)> boundary = new List<(Point2d A, Point2d B)>();
    //        foreach (var kv in edgeUse)
    //        {
    //            if (kv.Value == 1)
    //                boundary.Add((points[kv.Key.U], points[kv.Key.V]));
    //        }

    //        return boundary;
    //    }

    //    private static List<TriangleIndex> BuildDelaunayTriangles(List<Point2d> points, double tolerance)
    //    {
    //        List<Point2d> all = new List<Point2d>(points);
    //        int originalCount = points.Count;

    //        GetSuperTriangle(points, out Point2d s1, out Point2d s2, out Point2d s3);
    //        int superA = all.Count;
    //        all.Add(s1);
    //        int superB = all.Count;
    //        all.Add(s2);
    //        int superC = all.Count;
    //        all.Add(s3);

    //        List<TriangleIndex> triangles = new List<TriangleIndex>
    //        {
    //            EnsureCcw(new TriangleIndex(superA, superB, superC), all)
    //        };

    //        for (int pIndex = 0; pIndex < originalCount; pIndex++)
    //        {
    //            Point2d p = all[pIndex];
    //            List<TriangleIndex> bad = new List<TriangleIndex>();

    //            foreach (TriangleIndex t in triangles)
    //            {
    //                if (PointInCircumcircle(p, all[t.A], all[t.B], all[t.C], tolerance))
    //                    bad.Add(t);
    //            }

    //            Dictionary<(int U, int V), int> polygon = new Dictionary<(int U, int V), int>();
    //            foreach (TriangleIndex t in bad)
    //            {
    //                AddIndexedEdge(polygon, t.A, t.B);
    //                AddIndexedEdge(polygon, t.B, t.C);
    //                AddIndexedEdge(polygon, t.C, t.A);
    //            }

    //            triangles = triangles.Except(bad).ToList();

    //            foreach (var kv in polygon)
    //            {
    //                if (kv.Value != 1)
    //                    continue;

    //                TriangleIndex nt = EnsureCcw(new TriangleIndex(kv.Key.U, kv.Key.V, pIndex), all);
    //                triangles.Add(nt);
    //            }
    //        }

    //        triangles = triangles
    //            .Where(t => t.A < originalCount && t.B < originalCount && t.C < originalCount)
    //            .ToList();

    //        return triangles;
    //    }

    //    private static void AddIndexedEdge(Dictionary<(int U, int V), int> map, int a, int b)
    //    {
    //        (int U, int V) key = a < b ? (a, b) : (b, a);
    //        if (map.TryGetValue(key, out int count))
    //            map[key] = count + 1;
    //        else
    //            map[key] = 1;
    //    }

    //    private static TriangleIndex EnsureCcw(TriangleIndex tri, List<Point2d> pts)
    //    {
    //        Point2d a = pts[tri.A];
    //        Point2d b = pts[tri.B];
    //        Point2d c = pts[tri.C];

    //        if (Cross(a, b, c) < 0)
    //            return new TriangleIndex(tri.A, tri.C, tri.B);

    //        return tri;
    //    }

    //    private static void GetSuperTriangle(List<Point2d> points, out Point2d a, out Point2d b, out Point2d c)
    //    {
    //        double minX = points.Min(p => p.X);
    //        double minY = points.Min(p => p.Y);
    //        double maxX = points.Max(p => p.X);
    //        double maxY = points.Max(p => p.Y);

    //        double dx = maxX - minX;
    //        double dy = maxY - minY;
    //        double delta = Math.Max(dx, dy);
    //        if (delta <= 0.0)
    //            delta = 1.0;

    //        double midX = (minX + maxX) * 0.5;
    //        double midY = (minY + maxY) * 0.5;
    //        double span = delta * 20.0;

    //        a = new Point2d(midX - 2.0 * span, midY - span);
    //        b = new Point2d(midX, midY + 2.0 * span);
    //        c = new Point2d(midX + 2.0 * span, midY - span);
    //    }

    //    private static bool PointInCircumcircle(Point2d p, Point2d a, Point2d b, Point2d c, double tolerance)
    //    {
    //        if (!TryGetCircumcenter(a, b, c, out Point2d center))
    //            return false;

    //        double r2 = DistanceSquared(center, a);
    //        double d2 = DistanceSquared(center, p);
    //        return d2 <= r2 + tolerance;
    //    }

    //    private static bool TryGetCircumradius(Point2d a, Point2d b, Point2d c, out double radius)
    //    {
    //        if (!TryGetCircumcenter(a, b, c, out Point2d center))
    //        {
    //            radius = double.MaxValue;
    //            return false;
    //        }

    //        radius = Math.Sqrt(DistanceSquared(center, a));
    //        return true;
    //    }

    //    private static bool TryGetCircumcenter(Point2d a, Point2d b, Point2d c, out Point2d center)
    //    {
    //        double ax = a.X;
    //        double ay = a.Y;
    //        double bx = b.X;
    //        double by = b.Y;
    //        double cx = c.X;
    //        double cy = c.Y;

    //        double d = 2.0 * (ax * (by - cy) + bx * (cy - ay) + cx * (ay - by));
    //        if (Math.Abs(d) < 1e-12)
    //        {
    //            center = default;
    //            return false;
    //        }

    //        double ax2ay2 = ax * ax + ay * ay;
    //        double bx2by2 = bx * bx + by * by;
    //        double cx2cy2 = cx * cx + cy * cy;

    //        double ux = (ax2ay2 * (by - cy) + bx2by2 * (cy - ay) + cx2cy2 * (ay - by)) / d;
    //        double uy = (ax2ay2 * (cx - bx) + bx2by2 * (ax - cx) + cx2cy2 * (bx - ax)) / d;

    //        center = new Point2d(ux, uy);
    //        return true;
    //    }

    //    private void DrawOuterBoundaryFromEdges(List<Polyline> brickPolylines, BlockTableRecord btr, Transaction tr)
    //    {
    //        if (brickPolylines == null || brickPolylines.Count == 0)
    //            return;

    //        Dictionary<string, EdgeInfo> edgeMap = new Dictionary<string, EdgeInfo>();
    //        foreach (Polyline pl in brickPolylines)
    //        {
    //            if (pl == null || !pl.Closed || pl.NumberOfVertices < 3)
    //                continue;

    //            CollectEdgesFromBrick(pl, edgeMap);
    //        }

    //        List<(Point2d A, Point2d B)> boundaryEdges = edgeMap
    //            .Where(kv => kv.Value.Count == 1)
    //            .Select(kv => (kv.Value.A, kv.Value.B))
    //            .ToList();

    //        if (boundaryEdges.Count == 0)
    //            return;

    //        if (TryBuildClosedLoopFromOuterEdges(boundaryEdges, out List<Point2d> loopVertices))
    //        {
    //            Polyline boundary = new Polyline();
    //            for (int i = 0; i < loopVertices.Count; i++)
    //                boundary.AddVertexAt(i, loopVertices[i], 0, 0, 0);

    //            boundary.Closed = true;
    //            boundary.Color = Color.FromColorIndex(ColorMethod.ByAci, 2);
    //            btr.AppendEntity(boundary);
    //            tr.AddNewlyCreatedDBObject(boundary, true);
    //            return;
    //        }

    //        // Fallback for non-manifold edge sets: build all loops and pick largest.
    //        List<Polyline> loops = BuildPolylinesFromEdges(boundaryEdges);
    //        if (loops.Count == 0)
    //            return;

    //        Polyline outer = loops.OrderByDescending(GetAbsAreaSafe).FirstOrDefault();
    //        if (outer == null)
    //        {
    //            foreach (Polyline loop in loops)
    //                loop.Dispose();
    //            return;
    //        }

    //        outer.Color = Color.FromColorIndex(ColorMethod.ByAci, 3);
    //        btr.AppendEntity(outer);
    //        tr.AddNewlyCreatedDBObject(outer, true);

    //        foreach (Polyline loop in loops)
    //        {
    //            if (!object.ReferenceEquals(loop, outer))
    //                loop.Dispose();
    //        }
    //    }

    //    private bool TryBuildClosedLoopFromOuterEdges(List<(Point2d A, Point2d B)> outerEdges, out List<Point2d> loop)
    //    {
    //        const double tol = 1e-4;
    //        loop = new List<Point2d>();

    //        if (outerEdges == null || outerEdges.Count < 3)
    //            return false;

    //        Dictionary<string, Point2d> vertices = new Dictionary<string, Point2d>();
    //        Dictionary<string, List<Point2d>> adjacency = new Dictionary<string, List<Point2d>>();

    //        void AddNeighbor(Point2d from, Point2d to)
    //        {
    //            string fromKey = MakePointKey(from, tol);
    //            if (!vertices.ContainsKey(fromKey))
    //                vertices[fromKey] = from;

    //            if (!adjacency.TryGetValue(fromKey, out List<Point2d> neighbors))
    //            {
    //                neighbors = new List<Point2d>();
    //                adjacency[fromKey] = neighbors;
    //            }

    //            if (!neighbors.Any(n => IsSame(n, to, tol)))
    //                neighbors.Add(to);
    //        }

    //        foreach (var e in outerEdges)
    //        {
    //            AddNeighbor(e.A, e.B);
    //            AddNeighbor(e.B, e.A);
    //        }

    //        if (vertices.Count == 0)
    //            return false;

    //        Point2d start = vertices.Values.OrderBy(p => p.X).ThenBy(p => p.Y).First();
    //        string startKey = MakePointKey(start, tol);
    //        if (!adjacency.TryGetValue(startKey, out List<Point2d> startNeighbors) || startNeighbors.Count == 0)
    //            return false;

    //        Point2d next = startNeighbors
    //            .OrderBy(p => Math.Atan2(p.Y - start.Y, p.X - start.X))
    //            .First();

    //        HashSet<string> usedEdges = new HashSet<string>();
    //        loop.Add(start);
    //        loop.Add(next);
    //        usedEdges.Add(MakeEdgeKey(start, next, tol));

    //        Point2d prev = start;
    //        Point2d current = next;

    //        int guard = outerEdges.Count + 5;
    //        while (guard-- > 0)
    //        {
    //            string currentKey = MakePointKey(current, tol);
    //            if (!adjacency.TryGetValue(currentKey, out List<Point2d> neighbors) || neighbors.Count == 0)
    //                return false;

    //            List<Point2d> candidates = neighbors
    //                .Where(p => !IsSame(p, prev, tol))
    //                .ToList();

    //            if (candidates.Count == 0)
    //                return false;

    //            Point2d chosen = candidates.Count == 1
    //                ? candidates[0]
    //                : SelectNextByTurn(prev, current, candidates);

    //            string edgeKey = MakeEdgeKey(current, chosen, tol);
    //            if (usedEdges.Contains(edgeKey) && !IsSame(chosen, start, tol))
    //                return false;

    //            if (IsSame(chosen, start, tol))
    //            {
    //                if (loop.Count >= 3)
    //                    return true;
    //                return false;
    //            }

    //            usedEdges.Add(edgeKey);
    //            loop.Add(chosen);
    //            prev = current;
    //            current = chosen;
    //        }

    //        return false;
    //    }

    //    private static Point2d SelectNextByTurn(Point2d prev, Point2d current, List<Point2d> candidates)
    //    {
    //        double baseAngle = Math.Atan2(current.Y - prev.Y, current.X - prev.X);
    //        return candidates
    //            .OrderBy(p =>
    //            {
    //                double candidateAngle = Math.Atan2(p.Y - current.Y, p.X - current.X);
    //                double diff = candidateAngle - baseAngle;
    //                while (diff <= 0) diff += Math.PI * 2.0;
    //                return diff;
    //            })
    //            .ThenBy(p => DistanceSquared(current, p))
    //            .First();
    //    }

    //    private static string MakePointKey(Point2d p, double tol)
    //    {
    //        Point2d n = new Point2d(
    //            Math.Round(p.X / tol) * tol,
    //            Math.Round(p.Y / tol) * tol);
    //        return $"{n.X:F4},{n.Y:F4}";
    //    }

    //    private static double GetAbsAreaSafe(Polyline pl)
    //    {
    //        try
    //        {
    //            return Math.Abs(pl.Area);
    //        }
    //        catch
    //        {
    //            return 0.0;
    //        }
    //    }

    //    public static List<Point2d> BuildOuterPolylineWithAllVertices(List<Point2d> allVertices, List<Point2d> hull, double eps = 1e-9)
    //    {
    //        List<Point2d> result = new();

    //        for (int i = 0; i < hull.Count; i++)
    //        {
    //            Point2d a = hull[i];
    //            Point2d b = hull[(i + 1) % hull.Count];

    //            // hull edge 위에 있는 모든 꼭지점 수집
    //            var onEdge = allVertices
    //                .Where(p => IsPointOnSegment2(a, b, p, eps))
    //                .OrderBy(p => DistanceAlong(a, b, p))
    //                .ToList();

    //            // seam 중복 제거
    //            if (result.Count > 0)
    //            {
    //                onEdge = onEdge
    //                    .Where(p => !PointsEqual(result.Last(), p, eps))
    //                    .ToList();
    //            }

    //            result.AddRange(onEdge);
    //        }

    //        // 폐합 중복 제거
    //        if (result.Count > 1 && PointsEqual(result[0], result[^1], eps))
    //            result.RemoveAt(result.Count - 1);

    //        return result;
    //    }

    //    private static bool IsPointOnSegment2(Point2d a, Point2d b, Point2d p, double eps)
    //    {
    //        Vector2d ab = b - a;
    //        Vector2d ap = p - a;

    //        // collinear
    //        if (Math.Abs(ab.X * ap.Y - ab.Y * ap.X) > eps)
    //            return false;

    //        double dot = ap.DotProduct(ab);
    //        if (dot < -eps) return false;
    //        if (dot > ab.DotProduct(ab) + eps) return false;

    //        return true;
    //    }

    //    private static double DistanceAlong(Point2d a, Point2d b, Point2d p)
    //    {
    //        return (p - a).DotProduct(b - a);
    //    }

    //}
    #endregion
}
