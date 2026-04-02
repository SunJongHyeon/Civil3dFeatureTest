using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.Colors;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.EditorInput;
using Autodesk.AutoCAD.Geometry;
using Autodesk.AutoCAD.Runtime;
using Autodesk.Civil.ApplicationServices;
using ClosedXML.Excel;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;

namespace Civil3dFeatureTest
{
    public class StepCommand
    {
        private static bool _dependencyResolved;

        private sealed class Segment2D
        {
            public Point2d A;
            public Point2d B;
        }

        private sealed class HalfEdge
        {
            public int From;
            public int To;
            public int Twin;
            public int Next = -1;
            public double Angle;
            public bool Visited;
        }

        private sealed class StepRegionExportRow
        {
            public int StepNumber;
            public string OpCode = string.Empty;
            public string OpName = string.Empty;
            public int ItemNo;
            public double L1;
            public double L2;
        }

        [CommandMethod("ERWDCommand")]
        public void CombineTest1()
        {
            EnsureExcelDependencyLoaded();

            Document doc = Application.DocumentManager.MdiActiveDocument;
            Database db = doc.Database;
            Editor ed = doc.Editor;
            CivilDocument cdoc = CivilApplication.ActiveDocument;

            using (doc.LockDocument())
            using (Transaction tr = db.TransactionManager.StartTransaction())
            {
                BlockTable bt = (BlockTable)tr.GetObject(db.BlockTableId, OpenMode.ForRead);
                BlockTableRecord btr = (BlockTableRecord)tr.GetObject(bt[BlockTableRecord.ModelSpace], OpenMode.ForWrite);

                TypedValue[] typedValues =
                {
                    new TypedValue((int)DxfCode.Operator, "<OR"),
                    new TypedValue((int)DxfCode.Start, "LWPOLYLINE"),
                    new TypedValue((int)DxfCode.Start, "LINE"),
                    new TypedValue((int)DxfCode.Operator, "OR>")
                };

                PromptSelectionOptions pso = new PromptSelectionOptions
                {
                    MessageForAdding = "\nDrag Region",
                    MessageForRemoval = "\nDrag Region"
                };

                PromptSelectionResult psr = ed.GetSelection(pso, new SelectionFilter(typedValues));
                if (psr.Status != PromptStatus.OK)
                    return;

                List<Polyline> brickPolylines = new List<Polyline>();
                List<Line> flLines = new List<Line>();

                double minX = double.MaxValue, minY = double.MaxValue;
                double maxX = double.MinValue, maxY = double.MinValue;
                foreach (ObjectId id in psr.Value.GetObjectIds())
                {
                    Entity ent = tr.GetObject(id, OpenMode.ForRead) as Entity;
                    if (ent is Polyline pl && pl.Layer == "BRICK" && pl.Closed && pl.NumberOfVertices >= 3)
                    {
                        minX = Math.Min(minX, pl.Bounds.Value.MinPoint.X);
                        minY = Math.Min(minY, pl.Bounds.Value.MinPoint.Y);
                        maxX = Math.Max(maxX, pl.Bounds.Value.MaxPoint.X);
                        maxY = Math.Max(maxY, pl.Bounds.Value.MaxPoint.Y);
                        brickPolylines.Add(pl);
                    }                        
                    else if (ent is Line ln && IsFlNumberLayer(ln.Layer))
                    {
                        minX = Math.Min(minX, Math.Min(ln.StartPoint.X, ln.EndPoint.X));
                        minY = Math.Min(minY, Math.Min(ln.StartPoint.Y, ln.EndPoint.Y));
                        maxX = Math.Max(maxX, Math.Min(ln.StartPoint.X, ln.EndPoint.X));
                        maxY = Math.Max(maxY, Math.Min(ln.StartPoint.Y, ln.EndPoint.Y));
                        flLines.Add(ln);
                    }                        
                }

                if (brickPolylines.Count == 0)
                {
                    ed.WriteMessage("\nNo BRICK polylines found.");
                    return;
                }                

                #region Step1. 전체 영역 구하기 (빈 영역을 구하기 위해)
                const double tol = 1e-4;

                // Step A: collect segments from all BRICK polylines with normalization.
                List<Segment2D> rawSegments = CollectRawSegments(brickPolylines, tol);
                if (rawSegments.Count == 0)
                {
                    ed.WriteMessage("\nNo raw segments.");
                    return;
                }

                // Step B: collect split points from intersections (X/T/endpoint/collinear overlap).
                Dictionary<int, List<Point2d>> splitPoints = BuildSplitPoints(rawSegments, tol);

                // Step C: split segments by sorted split points.
                List<Segment2D> subSegments = SplitIntoSubSegments(rawSegments, splitPoints, tol);
                if (subSegments.Count == 0)
                {
                    ed.WriteMessage("\nNo sub-segments after split.");
                    return;
                }

                // Step D: undirected edge counting.
                Dictionary<string, (Point2d A, Point2d B, int Count)> counted = CountUndirectedEdges(subSegments, tol);
                List<Segment2D> boundarySegments = counted.Values
                    .Where(v => v.Count == 1)
                    .Select(v => new Segment2D { A = v.A, B = v.B })
                    .ToList();

                if (boundarySegments.Count == 0)
                {
                    ed.WriteMessage("\nNo boundary edges (count==1).");
                    return;
                }

                // Step E: build loops from boundary edges with angle sort + left-hand walk.
                BuildHalfEdgeGraph(boundarySegments, tol, out List<Point2d> vertices, out List<HalfEdge> halfEdges, out Dictionary<int, List<int>> outgoing);
                SortOutgoingByAngle(halfEdges, outgoing);
                LinkNextByLeftHandRule(halfEdges, outgoing);
                List<List<Point2d>> loops = WalkLoops(vertices, halfEdges, tol);

                if (loops.Count == 0)
                {
                    ed.WriteMessage("\nNo loops found.");
                    return;
                }

                // Draw loops: largest as red (outer), others green (holes/inner boundaries).
                int outerIndex = loops
                    .Select((loop, idx) => new { idx, area = Math.Abs(SignedArea(loop)) })
                    .OrderByDescending(x => x.area)
                    .First()
                    .idx;

                List<Point2d> outerPoints = loops[outerIndex];
                Polyline outerPoly = new Polyline();
                for (int i = 0; i < outerPoints.Count; i++)
                {
                    outerPoly.AddVertexAt(i, outerPoints[i], 0, 0, 0);
                }

                //outerPoly.Color = Color.FromColorIndex(ColorMethod.ByAci, 3);
                //btr.AppendEntity(outerPoly);
                //tr.AddNewlyCreatedDBObject(outerPoly, true);
                #endregion

                #region Step2. Brick 데이터를 이용해서 단 나누기
                // BRICK 폴리라인들을 Y값(MinPoint.Y) 기준으로 정렬
                var sortedBricks = brickPolylines
                    .OrderBy(p => p.Bounds.Value.MinPoint.Y)
                    .ToList();

                // 단 정보를 저장할 리스트(각 단의 Y범위와 X범위)
                List<StepInfo> steps = new List<StepInfo>();

                double tolerance = 0.001; // Y값 비교 허용 오차

                foreach (var brick in sortedBricks)
                {
                    double brickMinY = brick.Bounds.Value.MinPoint.Y;
                    double brickMaxY = brick.Bounds.Value.MaxPoint.Y;
                    double brickMinX = brick.Bounds.Value.MinPoint.X;
                    double brickMaxX = brick.Bounds.Value.MaxPoint.X;

                    // 기존 단에 속하는지 확인 (같은 Y 범위)
                    StepInfo existingStep = steps.FirstOrDefault(s =>
                        Math.Abs(s.MinY - brickMinY) < tolerance &&
                        Math.Abs(s.MaxY - brickMaxY) < tolerance);

                    if (existingStep != null)
                    {
                        // 기존 단의 X 범위 확장
                        existingStep.MinX = Math.Min(existingStep.MinX, brickMinX);
                        existingStep.MaxX = Math.Max(existingStep.MaxX, brickMaxX);
                    }
                    else
                    {
                        // 새로운 단 추가
                        steps.Add(new StepInfo
                        {
                            MinY = brickMinY,
                            MaxY = brickMaxY,
                            MinX = brickMinX,
                            MaxX = brickMaxX
                        });
                    }
                }

                // 단을 Y값 기준으로 정렬 (아래에서 위로)
                steps = steps.OrderBy(s => s.MinY).ToList();

                // 3. 단 정보 출력 (시각화 제거)
                ed.WriteMessage($"\n총 {steps.Count}개의 단이 감지되었습니다.");

                //2. Brick 폴리라인 영역 그룹화
                List<Polyline> filteredBrickPolys = new List<Polyline>();
                foreach (Polyline pl in brickPolylines)
                {
                    Extents3d ext = pl.Bounds.Value;
                    double polyMinX = ext.MinPoint.X;
                    double polyMinY = ext.MinPoint.Y;

                    //기준점 이상인 경우의 BRICK 폴리라인만 추가
                    if (polyMinX >= minX - tolerance && polyMinY >= minY - tolerance)
                        filteredBrickPolys.Add(pl);
                }

                //Y좌표를 이용하여 통합
                var sortedBrickPolys = filteredBrickPolys.GroupBy(pl => GetYCenter(pl)).ToDictionary(g => g.Key, g => g.ToList());
                if (sortedBrickPolys.Count == 0)
                    return;

                List<Polyline> mergedPolys = new List<Polyline>();
                foreach (var item in sortedBrickPolys)
                {
                    double yLevel = item.Key;
                    List<Polyline> groupedPoly = MergedGroup(item.Value);

                    foreach (var mp in groupedPoly)
                    {
                        Extents3d bounds = mp.Bounds.Value;
                        if (bounds.MinPoint.Y >= minY)
                        {
                            mergedPolys.Add(mp);

                            //mp.Color = Color.FromColorIndex(ColorMethod.ByAci, 3);
                            //btr.AppendEntity(mp);
                            //tr.AddNewlyCreatedDBObject(mp, true);
                        }
                    }
                }

                #endregion

                #region Step3. FL Line Elevation 구분
                List<Line> filteredFLLines = new List<Line>();
                foreach (Line fl in flLines)
                {
                    //기준점 Y보다 낮으면 패스
                    if (fl.StartPoint.Y < minY - tolerance || fl.EndPoint.Y < minY - tolerance)
                        continue;

                    if (fl.StartPoint.X < minX)
                    {
                        if (fl.EndPoint.X < minX)
                            continue;

                        Point3d newStart = new Point3d(minX, fl.StartPoint.Y, fl.StartPoint.Z);

                        Line newLine = new Line(newStart, fl.EndPoint);

                        newLine.Layer = fl.Layer;
                        filteredFLLines.Add(newLine);
                    }
                    else
                    {
                        filteredFLLines.Add(fl);
                    }
                }

                var sortedFLLines = filteredFLLines.GroupBy(fl => GetYCenter(fl)).ToDictionary(g => g.Key, g => g.ToList());

                List<Line> mergedLines = new List<Line>();
                int lineIndex = 1; // ✅ 추가

                foreach (var kv in sortedFLLines.OrderBy(x => x.Key))
                {
                    double yLevel = kv.Key;
                    List<Line> lines = kv.Value;

                    var sortedXCoordinates = lines
                        .OrderBy(fl => Math.Min(fl.StartPoint.X, fl.EndPoint.X))
                        .ToList();

                    List<(double minX, double maxX)> segments = new();
                    foreach (var line in sortedXCoordinates)
                    {
                        double minx = Math.Min(line.StartPoint.X, line.EndPoint.X);
                        double maxx = Math.Max(line.StartPoint.X, line.EndPoint.X);
                        segments.Add((minx, maxx));
                    }

                    List<(double minX, double maxX)> mergedSegments = new();
                    if (segments.Count > 0)
                    {
                        double currentMinx = segments[0].minX;
                        double currentMaxx = segments[0].maxX;

                        for (int i = 1; i < segments.Count; i++)
                        {
                            double nextMinx = segments[i].minX;
                            double nextMaxx = segments[i].maxX;

                            if (nextMinx <= currentMaxx + tolerance)
                                currentMaxx = Math.Max(currentMaxx, nextMaxx);
                            else
                            {
                                mergedSegments.Add((currentMinx, currentMaxx));
                                currentMinx = nextMinx;
                                currentMaxx = nextMaxx;
                            }
                        }

                        mergedSegments.Add((currentMinx, currentMaxx));
                    }

                    double z = lines[0].StartPoint.Z; // ✅ Z 유지

                    foreach (var segment in mergedSegments)
                    {
                        Point3d startPt = new Point3d(segment.minX, yLevel, z);
                        Point3d endPt = new Point3d(segment.maxX, yLevel, z);

                        double localStartX = segment.minX - minX;
                        double localEndX = segment.maxX - minX;
                        double localY = yLevel - minY;
                        double length = segment.maxX - segment.minX;

                        Line mergedLine = new Line(startPt, endPt);
                        mergedLine.Layer = lines[0].Layer; // ✅ 수정

                        if (length >= tolerance)
                        {
                            lineIndex++;
                        }

                        mergedLines.Add(mergedLine);
                        //btr.AppendEntity(mergedLine);
                        //tr.AddNewlyCreatedDBObject(mergedLine, true);
                    }
                }
                #endregion

                #region Step4. 영역 구분하기
                List<StepRegionExportRow> exportRows = new List<StepRegionExportRow>();
                for (int stepIndex = 0; stepIndex < steps.Count; stepIndex++)
                {
                    StepInfo step = steps[stepIndex];
                    int stepNumber = stepIndex + 1;

                    double yProbe = (step.MinY + step.MaxY) * 0.5;
                    List<(double start, double end)> wholeIntervals = GetHorizontalIntervalsOnPolygon(outerPoints, yProbe, tolerance);
                    List<(double start, double end)> frameIntervals = new List<(double start, double end)> { (minX, maxX) };
                    List<(double start, double end)> emptyCandidates = SubtractIntervals(frameIntervals, wholeIntervals, tolerance);

                    List<Polyline> bricksInStep = mergedPolys
                        .Where(mp =>
                        {
                            Extents3d ext = mp.Bounds.Value;
                            return Math.Abs(ext.MinPoint.Y - step.MinY) <= tolerance &&
                                   Math.Abs(ext.MaxPoint.Y - step.MaxY) <= tolerance;
                        })
                        .ToList();

                    List<Line> flTopLines = mergedLines
                        .Where(ml =>
                        {
                            double yLine = (ml.StartPoint.Y + ml.EndPoint.Y) * 0.5;
                            return Math.Abs(yLine - step.MaxY) <= tolerance;
                        })
                        .ToList();

                    double brickSpanMin = bricksInStep.Count > 0 ? bricksInStep.Min(b => b.Bounds.Value.MinPoint.X) : 0.0;
                    double brickSpanMax = bricksInStep.Count > 0 ? bricksInStep.Max(b => b.Bounds.Value.MaxPoint.X) : 0.0;

                    List<double> brickBoundaryXs = new List<double>();
                    foreach (Polyline mp in bricksInStep)
                    {
                        Extents3d ext = mp.Bounds.Value;
                        brickBoundaryXs.Add(ext.MinPoint.X);
                        brickBoundaryXs.Add(ext.MaxPoint.X);
                    }

                    #region 빈 영역
                    List<(double start, double end)> emptyIntervals = new List<(double start, double end)>();
                    foreach (var empty in emptyCandidates)
                    {
                        if (empty.end - empty.start <= tolerance)
                            continue;
                        // 종료 기준: 후보 빈 영역의 우측 끝이 BRICK 경계와 맞닿아야 유효한 빈 영역으로 본다.
                        if (!brickBoundaryXs.Any(x => Math.Abs(x - empty.end) <= tolerance))
                            continue;

                        emptyIntervals.Add(empty);

                        Polyline emptyPoly = new Polyline();
                        emptyPoly.AddVertexAt(0, new Point2d(empty.start, step.MinY), 0, 0, 0);
                        emptyPoly.AddVertexAt(1, new Point2d(empty.end, step.MinY), 0, 0, 0);
                        emptyPoly.AddVertexAt(2, new Point2d(empty.end, step.MaxY), 0, 0, 0);
                        emptyPoly.AddVertexAt(3, new Point2d(empty.start, step.MaxY), 0, 0, 0);
                        emptyPoly.Closed = true;
                        emptyPoly.Color = Color.FromColorIndex(ColorMethod.ByAci, 8);

                        //btr.AppendEntity(emptyPoly);
                        //tr.AddNewlyCreatedDBObject(emptyPoly, true);
                    }
                    emptyIntervals = MergeIntervals(emptyIntervals, tolerance);
                    AddRowsForIntervals(exportRows, stepNumber, "OP1", "빈 영역", emptyIntervals, minX, tolerance);
                    #endregion

                    #region BRICK 영역
                    List<(double start, double end)> brickIntervals = new List<(double start, double end)>();
                    if (bricksInStep.Count == 1)
                    {
                        Extents3d b = bricksInStep[0].Bounds.Value;
                        brickIntervals.Add((b.MinPoint.X, b.MaxPoint.X));
                    }
                    else if (bricksInStep.Count == 2)
                    {
                        brickIntervals.Add((brickSpanMin, brickSpanMax));
                    }
                    else if (bricksInStep.Count >= 3)
                    {
                        List<(double start, double end)> span = new List<(double start, double end)> { (brickSpanMin, brickSpanMax) };
                        brickIntervals = SubtractIntervals(span, emptyIntervals, tolerance);
                    }

                    foreach (var brick in MergeIntervals(brickIntervals, tolerance))
                    {
                        if (brick.end - brick.start <= tolerance)
                            continue;

                        Polyline brickPoly = new Polyline();
                        brickPoly.AddVertexAt(0, new Point2d(brick.start, step.MinY), 0, 0, 0);
                        brickPoly.AddVertexAt(1, new Point2d(brick.end, step.MinY), 0, 0, 0);
                        brickPoly.AddVertexAt(2, new Point2d(brick.end, step.MaxY), 0, 0, 0);
                        brickPoly.AddVertexAt(3, new Point2d(brick.start, step.MaxY), 0, 0, 0);
                        brickPoly.Closed = true;
                        brickPoly.Color = Color.FromColorIndex(ColorMethod.ByAci, 3);

                        //btr.AppendEntity(brickPoly);
                        //tr.AddNewlyCreatedDBObject(brickPoly, true);
                    }
                    brickIntervals = MergeIntervals(brickIntervals, tolerance);
                    AddRowsForIntervals(exportRows, stepNumber, "OP2", "BRICK", brickIntervals, minX, tolerance);
                    #endregion

                    #region FL 영역
                    List<(double start, double end)> flIntervals = flTopLines
                        .Select(l => (Math.Min(l.StartPoint.X, l.EndPoint.X), Math.Max(l.StartPoint.X, l.EndPoint.X)))
                        .ToList();

                    if (bricksInStep.Count > 0)
                    {
                        flIntervals = IntersectIntervals(flIntervals,new List<(double start, double end)> { (brickSpanMin, brickSpanMax) },tolerance);
                    }

                    foreach (var fl in MergeIntervals(flIntervals, tolerance))
                    {
                        if (fl.end - fl.start <= tolerance)
                            continue;

                        Polyline flPoly = new Polyline();
                        flPoly.AddVertexAt(0, new Point2d(fl.start, step.MinY), 0, 0, 0);
                        flPoly.AddVertexAt(1, new Point2d(fl.end, step.MinY), 0, 0, 0);
                        flPoly.AddVertexAt(2, new Point2d(fl.end, step.MaxY), 0, 0, 0);
                        flPoly.AddVertexAt(3, new Point2d(fl.start, step.MaxY), 0, 0, 0);
                        flPoly.Closed = true;
                        flPoly.Color = Color.FromColorIndex(ColorMethod.ByAci, 2);

                        //btr.AppendEntity(flPoly);
                        //tr.AddNewlyCreatedDBObject(flPoly, true);
                    }
                    flIntervals = MergeIntervals(flIntervals, tolerance);
                    AddRowsForIntervals(exportRows, stepNumber, "OP3", "FL", flIntervals, minX, tolerance);
                    #endregion
                }
                ExportStepDataToXlsx(exportRows, ed);
                #endregion

                tr.Commit();//
            }
        }

        private static List<Segment2D> CollectRawSegments(List<Polyline> brickPolylines, double tol)
        {
            List<Segment2D> segments = new List<Segment2D>();
            foreach (Polyline pl in brickPolylines)
            {
                int n = pl.NumberOfVertices;
                for (int i = 0; i < n; i++)
                {
                    Point2d a = Normalize(pl.GetPoint2dAt(i), tol);
                    Point2d b = Normalize(pl.GetPoint2dAt((i + 1) % n), tol);
                    if (DistanceSquared(a, b) <= tol * tol)
                        continue;
                    segments.Add(new Segment2D { A = a, B = b });
                }
            }

            return segments;
        }

        private static Dictionary<int, List<Point2d>> BuildSplitPoints(List<Segment2D> segments, double tol)
        {
            Dictionary<int, List<Point2d>> split = new Dictionary<int, List<Point2d>>();
            for (int i = 0; i < segments.Count; i++)
            {
                split[i] = new List<Point2d> { segments[i].A, segments[i].B };
            }

            for (int i = 0; i < segments.Count; i++)
            {
                for (int j = i + 1; j < segments.Count; j++)
                {
                    CollectIntersectionSplitPoints(segments[i], segments[j], split[i], split[j], tol);
                }
            }

            return split;
        }

        private static void CollectIntersectionSplitPoints(Segment2D s1, Segment2D s2, List<Point2d> split1, List<Point2d> split2, double tol)
        {
            Point2d a = s1.A;
            Point2d b = s1.B;
            Point2d c = s2.A;
            Point2d d = s2.B;

            double o1 = Cross(a, b, c);
            double o2 = Cross(a, b, d);
            double o3 = Cross(c, d, a);
            double o4 = Cross(c, d, b);

            bool collinear = Math.Abs(o1) <= tol && Math.Abs(o2) <= tol && Math.Abs(o3) <= tol && Math.Abs(o4) <= tol;
            if (collinear)
            {
                // Collinear overlap: add shared interval endpoints as split points.
                AddIfOnBoth(a, s1, s2, split1, split2, tol);
                AddIfOnBoth(b, s1, s2, split1, split2, tol);
                AddIfOnBoth(c, s1, s2, split1, split2, tol);
                AddIfOnBoth(d, s1, s2, split1, split2, tol);
                return;
            }

            if (TryLineIntersection(a, b, c, d, out Point2d ip) &&
                IsPointOnSegment(ip, a, b, tol) &&
                IsPointOnSegment(ip, c, d, tol))
            {
                AddUnique(split1, Normalize(ip, tol), tol);
                AddUnique(split2, Normalize(ip, tol), tol);
            }
        }

        private static List<Segment2D> SplitIntoSubSegments(List<Segment2D> segments, Dictionary<int, List<Point2d>> splitPoints, double tol)
        {
            List<Segment2D> result = new List<Segment2D>();

            for (int i = 0; i < segments.Count; i++)
            {
                Segment2D s = segments[i];
                List<Point2d> pts = splitPoints[i]
                    .OrderBy(p => ParamAlong(s.A, s.B, p))
                    .ToList();

                List<Point2d> uniq = new List<Point2d>();
                foreach (Point2d p in pts)
                    AddUnique(uniq, p, tol);

                for (int k = 0; k < uniq.Count - 1; k++)
                {
                    Point2d p0 = uniq[k];
                    Point2d p1 = uniq[k + 1];
                    if (DistanceSquared(p0, p1) <= tol * tol)
                        continue;
                    result.Add(new Segment2D { A = p0, B = p1 });
                }
            }

            return result;
        }

        private static Dictionary<string, (Point2d A, Point2d B, int Count)> CountUndirectedEdges(List<Segment2D> segments, double tol)
        {
            Dictionary<string, (Point2d A, Point2d B, int Count)> map = new Dictionary<string, (Point2d A, Point2d B, int Count)>();

            foreach (Segment2D s in segments)
            {
                Point2d a = Normalize(s.A, tol);
                Point2d b = Normalize(s.B, tol);
                string key = MakeUndirectedPointEdgeKey(a, b, tol);
                if (map.TryGetValue(key, out var item))
                {
                    item.Count++;
                    map[key] = item;
                }
                else
                {
                    map[key] = (a, b, 1);
                }
            }

            return map;
        }

        private static void BuildHalfEdgeGraph(
            List<Segment2D> boundarySegments,
            double tol,
            out List<Point2d> vertices,
            out List<HalfEdge> halfEdges,
            out Dictionary<int, List<int>> outgoing)
        {
            List<Point2d> localVertices = new List<Point2d>();
            List<HalfEdge> localHalfEdges = new List<HalfEdge>();
            Dictionary<int, List<int>> localOutgoing = new Dictionary<int, List<int>>();
            Dictionary<string, int> vMap = new Dictionary<string, int>();

            int GetVertexId(Point2d p)
            {
                Point2d n = Normalize(p, tol);
                string key = MakePointKey(n, tol);
                if (vMap.TryGetValue(key, out int id))
                    return id;
                id = localVertices.Count;
                localVertices.Add(n);
                vMap[key] = id;
                return id;
            }

            foreach (Segment2D s in boundarySegments)
            {
                int a = GetVertexId(s.A);
                int b = GetVertexId(s.B);
                if (a == b)
                    continue;

                int h0 = localHalfEdges.Count;
                int h1 = h0 + 1;

                localHalfEdges.Add(new HalfEdge
                {
                    From = a,
                    To = b,
                    Twin = h1,
                    Angle = Math.Atan2(localVertices[b].Y - localVertices[a].Y, localVertices[b].X - localVertices[a].X)
                });

                localHalfEdges.Add(new HalfEdge
                {
                    From = b,
                    To = a,
                    Twin = h0,
                    Angle = Math.Atan2(localVertices[a].Y - localVertices[b].Y, localVertices[a].X - localVertices[b].X)
                });

                AddOutgoing(localOutgoing, a, h0);
                AddOutgoing(localOutgoing, b, h1);
            }

            vertices = localVertices;
            halfEdges = localHalfEdges;
            outgoing = localOutgoing;
        }

        private static void SortOutgoingByAngle(List<HalfEdge> halfEdges, Dictionary<int, List<int>> outgoing)
        {
            foreach (KeyValuePair<int, List<int>> kv in outgoing)
                kv.Value.Sort((x, y) => halfEdges[x].Angle.CompareTo(halfEdges[y].Angle));
        }

        private static void LinkNextByLeftHandRule(List<HalfEdge> halfEdges, Dictionary<int, List<int>> outgoing)
        {
            const double twoPi = Math.PI * 2.0;
            const double eps = 1e-12;

            for (int i = 0; i < halfEdges.Count; i++)
            {
                HalfEdge he = halfEdges[i];
                if (!outgoing.TryGetValue(he.To, out List<int> candidates) || candidates.Count == 0)
                    continue;

                double reverse = NormalizeAngle(he.Angle + Math.PI);
                int best = -1;
                double bestDelta = double.MaxValue;

                foreach (int c in candidates)
                {
                    if (c == he.Twin)
                        continue;

                    double delta = NormalizeAngle(halfEdges[c].Angle - reverse);
                    if (delta < eps)
                        delta = twoPi;

                    if (delta < bestDelta)
                    {
                        bestDelta = delta;
                        best = c;
                    }
                }

                if (best < 0)
                    best = he.Twin;
                halfEdges[i].Next = best;
            }
        }

        private static List<List<Point2d>> WalkLoops(List<Point2d> vertices, List<HalfEdge> halfEdges, double tol)
        {
            List<List<Point2d>> loops = new List<List<Point2d>>();
            HashSet<string> uniq = new HashSet<string>();

            for (int i = 0; i < halfEdges.Count; i++)
            {
                if (halfEdges[i].Visited)
                    continue;

                List<Point2d> ring = new List<Point2d>();
                int start = i;
                int cur = i;
                int guard = halfEdges.Count + 10;
                bool closed = false;

                while (guard-- > 0)
                {
                    HalfEdge he = halfEdges[cur];
                    if (he.Visited)
                        break;

                    he.Visited = true;
                    ring.Add(vertices[he.From]);

                    if (he.Next < 0)
                        break;

                    cur = he.Next;
                    if (cur == start)
                    {
                        closed = true;
                        break;
                    }
                }

                if (!closed || ring.Count < 3 || Math.Abs(SignedArea(ring)) <= 1e-8)
                    continue;

                string key = CanonicalRingKey(ring, tol);
                if (uniq.Add(key))
                    loops.Add(ring);
            }

            return loops;
        }

        private static string CanonicalRingKey(List<Point2d> ring, double tol)
        {
            List<string> tokens = ring.Select(p => MakePointKey(p, tol)).ToList();
            return CanonicalSequence(tokens);
        }

        private static string CanonicalSequence(List<string> tokens)
        {
            int n = tokens.Count;
            string best = null;

            for (int i = 0; i < n; i++)
            {
                string[] seq = new string[n];
                for (int k = 0; k < n; k++)
                    seq[k] = tokens[(i + k) % n];
                string s = string.Join("|", seq);
                if (best == null || string.CompareOrdinal(s, best) < 0)
                    best = s;
            }

            List<string> rev = new List<string>(tokens);
            rev.Reverse();
            for (int i = 0; i < n; i++)
            {
                string[] seq = new string[n];
                for (int k = 0; k < n; k++)
                    seq[k] = rev[(i + k) % n];
                string s = string.Join("|", seq);
                if (best == null || string.CompareOrdinal(s, best) < 0)
                    best = s;
            }

            return best ?? string.Empty;
        }

        private static void AddIfOnBoth(Point2d p, Segment2D s1, Segment2D s2, List<Point2d> split1, List<Point2d> split2, double tol)
        {
            if (IsPointOnSegment(p, s1.A, s1.B, tol) && IsPointOnSegment(p, s2.A, s2.B, tol))
            {
                Point2d n = Normalize(p, tol);
                AddUnique(split1, n, tol);
                AddUnique(split2, n, tol);
            }
        }

        private static void AddOutgoing(Dictionary<int, List<int>> outgoing, int v, int heId)
        {
            if (!outgoing.TryGetValue(v, out List<int> list))
            {
                list = new List<int>();
                outgoing[v] = list;
            }

            list.Add(heId);
        }

        private static void AddUnique(List<Point2d> points, Point2d p, double tol)
        {
            if (!points.Any(x => DistanceSquared(x, p) <= tol * tol))
                points.Add(p);
        }

        private static bool TryLineIntersection(Point2d a, Point2d b, Point2d c, Point2d d, out Point2d ip)
        {
            double x1 = a.X, y1 = a.Y, x2 = b.X, y2 = b.Y;
            double x3 = c.X, y3 = c.Y, x4 = d.X, y4 = d.Y;

            double den = (x1 - x2) * (y3 - y4) - (y1 - y2) * (x3 - x4);
            if (Math.Abs(den) < 1e-12)
            {
                ip = default;
                return false;
            }

            double pre = x1 * y2 - y1 * x2;
            double post = x3 * y4 - y3 * x4;
            double x = (pre * (x3 - x4) - (x1 - x2) * post) / den;
            double y = (pre * (y3 - y4) - (y1 - y2) * post) / den;
            ip = new Point2d(x, y);
            return true;
        }

        private static bool IsPointOnSegment(Point2d p, Point2d a, Point2d b, double tol)
        {
            if (Math.Abs(Cross(a, b, p)) > tol)
                return false;

            return p.X >= Math.Min(a.X, b.X) - tol &&
                   p.X <= Math.Max(a.X, b.X) + tol &&
                   p.Y >= Math.Min(a.Y, b.Y) - tol &&
                   p.Y <= Math.Max(a.Y, b.Y) + tol;
        }

        private static double ParamAlong(Point2d a, Point2d b, Point2d p)
        {
            double dx = b.X - a.X;
            double dy = b.Y - a.Y;
            double len2 = dx * dx + dy * dy;
            if (len2 <= 1e-20)
                return 0.0;
            return ((p.X - a.X) * dx + (p.Y - a.Y) * dy) / len2;
        }

        private static double SignedArea(List<Point2d> pts)
        {
            double area2 = 0.0;
            for (int i = 0; i < pts.Count; i++)
            {
                Point2d a = pts[i];
                Point2d b = pts[(i + 1) % pts.Count];
                area2 += a.X * b.Y - b.X * a.Y;
            }

            return area2 * 0.5;
        }

        private static double NormalizeAngle(double angle)
        {
            double twoPi = Math.PI * 2.0;
            while (angle < 0) angle += twoPi;
            while (angle >= twoPi) angle -= twoPi;
            return angle;
        }

        private static double Cross(Point2d o, Point2d a, Point2d b)
        {
            return (a.X - o.X) * (b.Y - o.Y) - (a.Y - o.Y) * (b.X - o.X);
        }

        private static double DistanceSquared(Point2d a, Point2d b)
        {
            double dx = a.X - b.X;
            double dy = a.Y - b.Y;
            return dx * dx + dy * dy;
        }

        private static Point2d Normalize(Point2d p, double tol)
        {
            return new Point2d(
                Math.Round(p.X / tol) * tol,
                Math.Round(p.Y / tol) * tol);
        }

        private static string MakePointKey(Point2d p, double tol)
        {
            Point2d n = Normalize(p, tol);
            return $"{n.X:F4},{n.Y:F4}";
        }

        private static string MakeUndirectedPointEdgeKey(Point2d a, Point2d b, double tol)
        {
            string ka = MakePointKey(a, tol);
            string kb = MakePointKey(b, tol);
            return string.CompareOrdinal(ka, kb) <= 0 ? $"{ka}-{kb}" : $"{kb}-{ka}";
        }

        private static double GetYCenter(Polyline pl)
        {
            Extents3d b = pl.Bounds.Value;
            return Math.Round((b.MinPoint.Y + b.MaxPoint.Y) / 2.0, 3);
        }

        private static double GetYCenter(Line line)
        {
            Extents3d b = line.Bounds.Value;
            return Math.Round((b.MinPoint.Y + b.MaxPoint.Y) / 2.0, 3);
        }
        private static List<Polyline> MergedGroup(List<Polyline> polylines)
        {
            if (polylines == null || polylines.Count == 0)
                return new List<Polyline>();
            var sorted = SortByX(polylines);
            List<List<Polyline>> mergedSets = new List<List<Polyline>>();
            List<Polyline> cur = new List<Polyline> { sorted[0] };
            for (int i = 1; i < sorted.Count; i++)
            {
                Polyline prev = sorted[i - 1];
                Polyline next = sorted[i];
                double prevXmax = prev.Bounds.Value.MaxPoint.X;
                double nextXmin = next.Bounds.Value.MinPoint.X;
                if (Math.Abs(prevXmax - nextXmin) < 1e-3)
                {
                    cur.Add(next);
                }
                else
                {
                    mergedSets.Add(cur);
                    cur = new List<Polyline> { next };
                }
            }
            mergedSets.Add(cur);
            List<Polyline> finalMerged = new List<Polyline>();
            foreach (var g in mergedSets)
                finalMerged.Add(CreateMergedPoly(g));
            return finalMerged;
        }
        private static List<Polyline> SortByX(List<Polyline> polylines)
        {
            return polylines.OrderBy(pl => pl.Bounds.Value.MinPoint.X).ToList();
        }
        private static Polyline CreateMergedPoly(List<Polyline> polylines)
        {
            double xmin = polylines.Min(pl => pl.Bounds.Value.MinPoint.X);
            double xmax = polylines.Max(pl => pl.Bounds.Value.MaxPoint.X);
            double ymin = polylines.Min(pl => pl.Bounds.Value.MinPoint.Y);
            double ymax = polylines.Max(pl => pl.Bounds.Value.MaxPoint.Y);
            Polyline merged = new Polyline();
            merged.AddVertexAt(0, new Point2d(xmin, ymin), 0, 0, 0);
            merged.AddVertexAt(1, new Point2d(xmax, ymin), 0, 0, 0);
            merged.AddVertexAt(2, new Point2d(xmax, ymax), 0, 0, 0);
            merged.AddVertexAt(3, new Point2d(xmin, ymax), 0, 0, 0);
            merged.Closed = true;
            return merged;
        }

        private static List<(double start, double end)> GetHorizontalIntervalsOnPolygon(List<Point2d> polygon, double y, double tol)
        {
            List<double> xs = new List<double>();
            for (int i = 0; i < polygon.Count; i++)
            {
                Point2d a = polygon[i];
                Point2d b = polygon[(i + 1) % polygon.Count];

                if (Math.Abs(a.Y - b.Y) <= tol)
                    continue;

                bool crosses = (a.Y <= y + tol && b.Y > y + tol) || (b.Y <= y + tol && a.Y > y + tol);
                if (!crosses)
                    continue;

                double x = a.X + (y - a.Y) * (b.X - a.X) / (b.Y - a.Y);
                xs.Add(x);
            }

            xs.Sort();
            List<(double start, double end)> intervals = new List<(double start, double end)>();
            for (int i = 0; i + 1 < xs.Count; i += 2)
            {
                double s = xs[i];
                double e = xs[i + 1];
                if (e - s > tol)
                    intervals.Add((s, e));
            }

            return MergeIntervals(intervals, tol);
        }

        private static List<(double start, double end)> MergeIntervals(List<(double start, double end)> intervals, double tol)
        {
            if (intervals == null || intervals.Count == 0)
                return new List<(double start, double end)>();

            List<(double start, double end)> sorted = intervals
                .Select(it => it.start <= it.end ? it : (it.end, it.start))
                .OrderBy(it => it.Item1)
                .ThenBy(it => it.Item2)
                .ToList();

            List<(double start, double end)> merged = new List<(double start, double end)>
            {
                sorted[0]
            };

            for (int i = 1; i < sorted.Count; i++)
            {
                var last = merged[merged.Count - 1];
                var cur = sorted[i];
                if (cur.start <= last.end + tol)
                {
                    merged[merged.Count - 1] = (last.start, Math.Max(last.end, cur.end));
                }
                else
                {
                    merged.Add(cur);
                }
            }

            return merged;
        }

        private static List<(double start, double end)> SubtractIntervals(
            List<(double start, double end)> total,
            List<(double start, double end)> occupied,
            double tol)
        {
            List<(double start, double end)> totalMerged = MergeIntervals(total, tol);
            List<(double start, double end)> occMerged = MergeIntervals(occupied, tol);
            List<(double start, double end)> result = new List<(double start, double end)>();

            foreach (var t in totalMerged)
            {
                double cursor = t.start;
                foreach (var o in occMerged)
                {
                    if (o.end <= cursor + tol)
                        continue;

                    if (o.start >= t.end - tol)
                        break;

                    if (o.start > cursor + tol)
                    {
                        result.Add((cursor, Math.Min(o.start, t.end)));
                    }

                    cursor = Math.Max(cursor, o.end);
                    if (cursor >= t.end - tol)
                        break;
                }

                if (cursor < t.end - tol)
                    result.Add((cursor, t.end));
            }

            return MergeIntervals(result, tol);
        }

        private static List<(double start, double end)> IntersectIntervals(
            List<(double start, double end)> a,
            List<(double start, double end)> b,
            double tol)
        {
            List<(double start, double end)> aa = MergeIntervals(a, tol);
            List<(double start, double end)> bb = MergeIntervals(b, tol);
            List<(double start, double end)> result = new List<(double start, double end)>();

            int i = 0;
            int j = 0;
            while (i < aa.Count && j < bb.Count)
            {
                double s = Math.Max(aa[i].start, bb[j].start);
                double e = Math.Min(aa[i].end, bb[j].end);
                if (e - s > tol)
                    result.Add((s, e));

                if (aa[i].end < bb[j].end - tol)
                    i++;
                else
                    j++;
            }

            return result;
        }

        private static void AddRowsForIntervals(List<StepRegionExportRow> rows, int stepNumber, string opCode, string opName, List<(double start, double end)> intervals, double originX, double tol)
        {
            int itemNo = 1;
            foreach (var it in intervals.OrderBy(x => x.start))
            {
                if (it.end - it.start <= tol)
                    continue;

                rows.Add(new StepRegionExportRow
                {
                    StepNumber = stepNumber,
                    OpCode = opCode,
                    OpName = opName,
                    ItemNo = itemNo++,
                    L1 = it.start - originX,
                    L2 = it.end - it.start
                });
            }
        }

        private static void ExportStepDataToXlsx(List<StepRegionExportRow> rows, Editor ed)
        {
            if (rows.Count == 0)
            {
                ed.WriteMessage("No region data to export.");
                return;
            }

            string desktop = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
            string path = Path.Combine(desktop, $"StepRegionData_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx");

            using (XLWorkbook wb = new XLWorkbook())
            {
                IXLWorksheet ws = wb.Worksheets.Add("StepData");
                int currentRow = 1;
                int currentCol = 1;

                // Group rows by StepNumber
                var groupedByStep = rows.GroupBy(r => r.StepNumber)
                                        .OrderBy(g => g.Key)
                                        .ToDictionary(g => g.Key, g => g.ToList());

                // Determine maximum counts for each category across all steps
                int maxEmptyCount = 0;
                int maxBrickCount = 0;
                int maxFlCount = 0;

                foreach (var stepData in groupedByStep.Values)
                {
                    maxEmptyCount = Math.Max(maxEmptyCount, stepData.Count(r => r.OpCode == "OP1"));
                    maxBrickCount = Math.Max(maxBrickCount, stepData.Count(r => r.OpCode == "OP2"));
                    maxFlCount = Math.Max(maxFlCount, stepData.Count(r => r.OpCode == "OP3"));
                }

                // --- Write Headers ---
                // First row: Merged headers for categories
                ws.Cell(currentRow, currentCol).Value = "단수";
                ws.Cell(currentRow, currentCol).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                ws.Cell(currentRow, currentCol).Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
                ws.Range(currentRow, currentCol, currentRow + 1, currentCol).Merge(); // Merge with next row for "단수"
                currentCol++;

                int headerRow1StartCol = currentCol;

                for (int i = 1; i <= maxEmptyCount; i++)
                {
                    ws.Range(currentRow, currentCol, currentRow, currentCol + 1).Merge();
                    ws.Cell(currentRow, currentCol).Value = $"빈영역 {i}";
                    ws.Cell(currentRow, currentCol).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                    currentCol += 2;
                }
                for (int i = 1; i <= maxBrickCount; i++)
                {
                    ws.Range(currentRow, currentCol, currentRow, currentCol + 1).Merge();
                    ws.Cell(currentRow, currentCol).Value = $"BRICK {i}";
                    ws.Cell(currentRow, currentCol).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                    currentCol += 2;
                }
                for (int i = 1; i <= maxFlCount; i++)
                {
                    ws.Range(currentRow, currentCol, currentRow, currentCol + 1).Merge();
                    ws.Cell(currentRow, currentCol).Value = $"그리드 {i}";
                    ws.Cell(currentRow, currentCol).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                    currentCol += 2;
                }
                
                ws.Range(currentRow, headerRow1StartCol, currentRow, currentCol - 1).Style.Fill.BackgroundColor = XLColor.FromHtml("#DEEAF6");
                ws.Range(currentRow, headerRow1StartCol, currentRow, currentCol - 1).Style.Font.Bold = true;
                ws.Range(currentRow, headerRow1StartCol, currentRow, currentCol - 1).Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
                ws.Range(currentRow, headerRow1StartCol, currentRow, currentCol - 1).Style.Border.InsideBorder = XLBorderStyleValues.Thin;


                currentRow++; // Move to the second header row
                currentCol = 2; // Start from the second column for detail headers

                // Second row: Detail headers (L1, L2)
                for (int i = 1; i <= maxEmptyCount; i++)
                {
                    ws.Cell(currentRow, currentCol++).Value = "L1(원점→시작)";
                    ws.Cell(currentRow, currentCol++).Value = "L2(시작→끝)";
                }
                for (int i = 1; i <= maxBrickCount; i++)
                {
                    ws.Cell(currentRow, currentCol++).Value = "L1(원점→시작)";
                    ws.Cell(currentRow, currentCol++).Value = "L2(시작→끝)";
                }
                for (int i = 1; i <= maxFlCount; i++)
                {
                    ws.Cell(currentRow, currentCol++).Value = "L1(원점→시작)";
                    ws.Cell(currentRow, currentCol++).Value = "L2(시작→끝)";
                }

                ws.Range(currentRow, 1, currentRow, currentCol - 1).Style.Fill.BackgroundColor = XLColor.FromHtml("#BDD7EE");
                ws.Range(currentRow, 1, currentRow, currentCol - 1).Style.Font.Bold = true;
                ws.Range(currentRow, 1, currentRow, currentCol - 1).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                ws.Range(currentRow, 1, currentRow, currentCol - 1).Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
                ws.Range(currentRow, 1, currentRow, currentCol - 1).Style.Border.InsideBorder = XLBorderStyleValues.Thin;


                currentRow++; // Move to data rows

                // --- Write Data Rows ---
                foreach (var entry in groupedByStep)
                {
                    int stepNumber = entry.Key;
                    List<StepRegionExportRow> stepRows = entry.Value;

                    currentCol = 1;
                    ws.Cell(currentRow, currentCol++).Value = $"{stepNumber}단";

                    // Empty regions
                    var emptyRegions = stepRows.Where(r => r.OpCode == "OP1").OrderBy(r => r.ItemNo).ToList();
                    for (int i = 0; i < maxEmptyCount; i++)
                    {
                        if (i < emptyRegions.Count)
                        {
                            ws.Cell(currentRow, currentCol).Value = emptyRegions[i].L1;
                            ws.Cell(currentRow, currentCol++).Style.NumberFormat.Format = "0.000";
                            ws.Cell(currentRow, currentCol).Value = emptyRegions[i].L2;
                            ws.Cell(currentRow, currentCol++).Style.NumberFormat.Format = "0.000";
                        }
                        else
                        {
                            ws.Cell(currentRow, currentCol++).Value = "";
                            ws.Cell(currentRow, currentCol++).Value = "";
                        }
                    }

                    // BRICK regions
                    var brickRegions = stepRows.Where(r => r.OpCode == "OP2").OrderBy(r => r.ItemNo).ToList();
                    for (int i = 0; i < maxBrickCount; i++)
                    {
                        if (i < brickRegions.Count)
                        {
                            ws.Cell(currentRow, currentCol).Value = brickRegions[i].L1;
                            ws.Cell(currentRow, currentCol++).Style.NumberFormat.Format = "0.000";
                            ws.Cell(currentRow, currentCol).Value = brickRegions[i].L2;
                            ws.Cell(currentRow, currentCol++).Style.NumberFormat.Format = "0.000";
                        }
                        else
                        {
                            ws.Cell(currentRow, currentCol++).Value = "";
                            ws.Cell(currentRow, currentCol++).Value = "";
                        }
                    }

                    // FL regions
                    var flRegions = stepRows.Where(r => r.OpCode == "OP3").OrderBy(r => r.ItemNo).ToList();
                    for (int i = 0; i < maxFlCount; i++)
                    {
                        if (i < flRegions.Count)
                        {
                            ws.Cell(currentRow, currentCol).Value = flRegions[i].L1;
                            ws.Cell(currentRow, currentCol++).Style.NumberFormat.Format = "0.000";
                            ws.Cell(currentRow, currentCol).Value = flRegions[i].L2;
                            ws.Cell(currentRow, currentCol++).Style.NumberFormat.Format = "0.000";
                        }
                        else
                        {
                            ws.Cell(currentRow, currentCol++).Value = "";
                            ws.Cell(currentRow, currentCol++).Value = "";
                        }
                    }
                    
                    ws.Range(currentRow, 1, currentRow, currentCol - 1).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                    ws.Range(currentRow, 1, currentRow, currentCol - 1).Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
                    ws.Range(currentRow, 1, currentRow, currentCol - 1).Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
                    ws.Range(currentRow, 1, currentRow, currentCol - 1).Style.Border.InsideBorder = XLBorderStyleValues.Thin;


                    currentRow++;
                }

                ws.Columns().AdjustToContents();
                AutoFitColumnsByHeaderText(ws); // Add this line
                
                wb.SaveAs(path);
            }

            ed.WriteMessage($"Step data exported: {path}");
        }

        private static int GetVisualLength(string text)
        {
            int len = 0;
            foreach (char ch in text)
                len += ch <= 127 ? 1 : 2; // Assuming CJK characters are 2 units wide
            return len;
        }

        private static void AutoFitColumnsByHeaderText(IXLWorksheet ws)
        {
            // Only consider the first two rows (headers) for width calculation
            int headerRowsCount = 2; 
            int lastCol = ws.LastColumnUsed()?.ColumnNumber() ?? 1;

            for (int c = 1; c <= lastCol; c++)
            {
                IXLColumn col = ws.Column(c);
                double maxLen = 0;

                for (int r = 1; r <= headerRowsCount; r++) // Iterate only through header rows
                {
                    IXLCell cell = ws.Cell(r, c);
                    // If a cell is merged, its content is only in the top-left cell of the merged range.
                    // We only care about the actual content, not merged empty cells.
                    if (cell.IsMerged() && !cell.Address.Equals(cell.MergedRange().FirstCell().Address))
                        continue;

                    string text = cell.GetString();
                    if (!string.IsNullOrWhiteSpace(text))
                        maxLen = Math.Max(maxLen, GetVisualLength(text));
                }

                if (maxLen > 0)
                {
                    // Add some padding
                    double targetWidth = maxLen + 2; // 2 units for padding

                    // ClosedXML's AdjustToContents might already set a good width.
                    // We want to ensure our header-based width is at least this.
                    // Also, ensure it's not excessively large, capping at 70 as in the original.
                    col.Width = Math.Min(70, Math.Max(col.Width, targetWidth));
                }
            }
        }

        private static bool IsFlNumberLayer(string layerName)
        {
            if (string.IsNullOrEmpty(layerName))
                return false;

            if (!layerName.StartsWith("FL", StringComparison.Ordinal))
                return false;

            if (layerName.Length == 2)
                return false;

            return int.TryParse(layerName.Substring(2), out _);
        }

        private static List<Point2d> BuildConvexHull(List<Point2d> points, double tol)
        {
            List<Point2d> sorted = points
                .Select(p => Normalize(p, tol))
                .Distinct(new Point2dComparer(tol))
                .OrderBy(p => p.X)
                .ThenBy(p => p.Y)
                .ToList();

            if (sorted.Count <= 2)
                return sorted;

            const double eps = 1e-12;
            List<Point2d> lower = new List<Point2d>();
            foreach (Point2d p in sorted)
            {
                while (lower.Count >= 2 && Cross(lower[lower.Count - 2], lower[lower.Count - 1], p) <= eps)
                    lower.RemoveAt(lower.Count - 1);
                lower.Add(p);
            }

            List<Point2d> upper = new List<Point2d>();
            for (int i = sorted.Count - 1; i >= 0; i--)
            {
                Point2d p = sorted[i];
                while (upper.Count >= 2 && Cross(upper[upper.Count - 2], upper[upper.Count - 1], p) <= eps)
                    upper.RemoveAt(upper.Count - 1);
                upper.Add(p);
            }

            lower.RemoveAt(lower.Count - 1);
            upper.RemoveAt(upper.Count - 1);
            lower.AddRange(upper);
            return lower;
        }

        private sealed class Point2dComparer : IEqualityComparer<Point2d>
        {
            private readonly double _tol;
            public Point2dComparer(double tol) => _tol = tol;
            public bool Equals(Point2d x, Point2d y) => DistanceSquared(x, y) <= _tol * _tol;
            public int GetHashCode(Point2d p)
            {
                Point2d n = Normalize(p, _tol);
                return HashCode.Combine(Math.Round(n.X, 4), Math.Round(n.Y, 4));
            }
        }

        private static void EnsureExcelDependencyLoaded()
        {
            if (_dependencyResolved)
                return;

            string? baseDir = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
            if (string.IsNullOrEmpty(baseDir))
                return;

            string depPath = Path.Combine(baseDir, "ExcelNumberFormat.dll");
            if (!File.Exists(depPath))
                throw new FileNotFoundException($"Excel dependency not found: {depPath}");

            Assembly.LoadFrom(depPath);
            _dependencyResolved = true;
        }
    }
}

