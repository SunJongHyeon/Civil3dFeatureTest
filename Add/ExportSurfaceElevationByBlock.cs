using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.EditorInput;
using Autodesk.AutoCAD.Geometry;
using Autodesk.AutoCAD.Runtime;
using Autodesk.Civil.ApplicationServices;
using Autodesk.Civil.DatabaseServices;
using ClosedXML.Excel;
using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Civil3dFeatureTest.Add
{
	public class ExportSurfaceElevationByBlock
	{
		[CommandMethod("ExportSurfaceElevationByBlockCommand")]
		public void RunExportSurfaceElevationByBlock()
		{
			Document doc = Application.DocumentManager.MdiActiveDocument;
			Database db = doc.Database;
			Editor ed = doc.Editor;
			CivilDocument cdoc = CivilApplication.ActiveDocument;

			using (doc.LockDocument())
			{
				using (Transaction tr = db.TransactionManager.StartTransaction())
				{
					BlockTable bt = (BlockTable)tr.GetObject(db.BlockTableId, OpenMode.ForRead);
					BlockTableRecord btr = (BlockTableRecord)tr.GetObject(bt[BlockTableRecord.ModelSpace], OpenMode.ForWrite);

					#region 블록 객체들 선택

					TypedValue[] typedValues = { new TypedValue((int)DxfCode.Start, "INSERT") };

					PromptSelectionOptions pso = new PromptSelectionOptions
					{
						MessageForAdding = "\n전체 블록 선택 : ",
						MessageForRemoval = "\n전체 블록 선택 : ",
					};

					PromptSelectionResult psr = ed.GetSelection(pso, new SelectionFilter(typedValues));
					if (psr.Status != PromptStatus.OK)
						return;

					ObjectId[] blockIds = psr.Value.GetObjectIds();
					if (blockIds.Length == 0)
						return;

					List<BlockReference> blockReferences = new List<BlockReference>();
					foreach (ObjectId blockId in blockIds)
					{
						BlockReference blockReference = tr.GetObject(blockId, OpenMode.ForRead) as BlockReference;
						blockReferences.Add(blockReference);
					}

					var options = new PromptEntityOptions("첫번째 블록 선택 (1번 기준 블록)");
					options.SetRejectMessage("블록을 선택해주세요.");
					options.AddAllowedClass(typeof(BlockReference), true);
					var entityResult = ed.GetEntity(options);
					if (entityResult.Status != PromptStatus.OK)
						return;

					ObjectId firstBlockId = entityResult.ObjectId;
					int startIndex = blockReferences.FindIndex(b => b.ObjectId == firstBlockId);
					if (startIndex < 0)
					{
						ed.WriteMessage("\n1번 블록이 선택된 블록 목록에 포함되어 있지 않습니다.");
						return;
					}

					#endregion

					#region 정렬 방향 선택

					var kwOptions = new PromptKeywordOptions("\n정렬 방향 선택")
					{
						AllowNone = false,
					};
					kwOptions.Keywords.Add("C", "C", "시계방향(C)");
					kwOptions.Keywords.Add("R", "R", "반시계방향(R)");
					kwOptions.Keywords.Default = "C";

					PromptResult kwResult = ed.GetKeywords(kwOptions);
					if (kwResult.Status != PromptStatus.OK)
						return;

					bool clockwise = kwResult.StringResult == "C";

					#endregion

					#region 지표면 선택

					typedValues = new TypedValue[] { new TypedValue((int)DxfCode.Start, "AECC_TIN_SURFACE") };

					pso = new PromptSelectionOptions
					{
						MessageForAdding = "\n지표면 선택 : ",
						MessageForRemoval = "\n지표면 선택 : ",
					};

					psr = ed.GetSelection(pso, new SelectionFilter(typedValues));
					if (psr.Status != PromptStatus.OK)
						return;

					ObjectId[] tinSurfaceIds = psr.Value.GetObjectIds();
					if (tinSurfaceIds.Length == 0)
						return;

					List<TinSurface> tinSurfaces = new List<TinSurface>();
					foreach (ObjectId tinSurfaceId in tinSurfaceIds)
					{
						TinSurface tinSurface = tr.GetObject(tinSurfaceId, OpenMode.ForRead) as TinSurface;
						tinSurfaces.Add(tinSurface);
					}

					#endregion

					#region 블록 참조와 지표면의 교차점에서 고도 추출

					double[][] blockElevations = new double[blockReferences.Count][];
					for (int i = 0; i < blockReferences.Count; i++)
					{
						BlockReference blockReference = blockReferences[i];
						double[] elevations = new double[tinSurfaces.Count];
						for (int j = 0; j < tinSurfaces.Count; j++)
						{
							TinSurface tinSurface = tinSurfaces[j];
							Point3d blockPosition = blockReference.Position;

							try
							{
								elevations[j] = tinSurface.FindElevationAtXY(blockPosition.X, blockPosition.Y);
							}
							catch (Autodesk.Civil.PointNotOnEntityException)
							{
								elevations[j] = double.NaN; // 지표면 범위 밖
							}
						}
						blockElevations[i] = elevations;
					}

					#endregion

					#region 블록 정렬 (Convex Hull + 내부 점 삽입)

					List<int> sortedIndices = SortByConvexHull(blockReferences, startIndex, clockwise);

					var pts2 = blockReferences.Select(b => new Point2d(b.Position.X, b.Position.Y)).ToList();
					var hullDbg = ConvexHullIndices(pts2, clockwise);
					System.Diagnostics.Debug.WriteLine("=== 정렬 결과 (Convex Hull) ===");
					for (int i = 0; i < sortedIndices.Count; i++)
					{
						var br = blockReferences[sortedIndices[i]];
						string mark = hullDbg.Contains(sortedIndices[i]) ? "[H]" : "[I]";
						System.Diagnostics.Debug.WriteLine($"{i + 1}번 {mark}: {br.Name} ({br.Position.X:F1}, {br.Position.Y:F1})");
					}

					#endregion

					#region 정렬 순서 확인용 DBText 표시

					// 레이어 "블록 정렬 번호" 생성 (없으면)
					const string sortLayerName = "블록 정렬 번호";
					LayerTable lt = (LayerTable)tr.GetObject(db.LayerTableId, OpenMode.ForRead);
					if (!lt.Has(sortLayerName))
					{
						lt.UpgradeOpen();
						var ltr = new LayerTableRecord
						{
							Name = sortLayerName,
							Color = Autodesk.AutoCAD.Colors.Color.FromColorIndex(Autodesk.AutoCAD.Colors.ColorMethod.ByAci, 1), // 빨간색
						};
						lt.Add(ltr);
						tr.AddNewlyCreatedDBObject(ltr, true);
					}

					for (int i = 0; i < sortedIndices.Count; i++)
					{
						Point3d pos = blockReferences[sortedIndices[i]].Position;
						DBText text = new DBText
						{
							TextString = (i + 1).ToString(),
							Position = new Point3d(pos.X, pos.Y, pos.Z),
							Height = 2.0,
							Layer = sortLayerName,
						};

						btr.AppendEntity(text);
						tr.AddNewlyCreatedDBObject(text, true);
					}

					#endregion

					#region Excel 내보내기

					string savePath = GetSavePath();
					if (savePath == null)
						return;

					ExportToExcel(savePath, blockReferences, tinSurfaces, blockElevations, sortedIndices);
					ed.WriteMessage($"\n저장 완료: {savePath}");

					#endregion

					tr.Commit();
				}
			}
		}

		/// <summary>
		/// Convex Hull 외곽 순회 + 내부 점은 가장 가까운 hull edge에 삽입하여 정렬합니다.
		/// </summary>
		/// <param name="blockRefs">전체 블록 참조 리스트</param>
		/// <param name="startIndex">1번 블록의 인덱스 (항상 결과의 첫 번째)</param>
		/// <param name="clockwise">true = 시계방향, false = 반시계방향</param>
		private List<int> SortByConvexHull(List<BlockReference> blockRefs, int startIndex, bool clockwise)
		{
			var pts = blockRefs.Select(b => new Point2d(b.Position.X, b.Position.Y)).ToList();

			// 1. Convex Hull 계산 (시계/반시계 방향 적용)
			List<int> hull = ConvexHullIndices(pts, clockwise);

			var hullSet = new HashSet<int>(hull);

			// 2. Hull에서 startIndex에 가장 가까운 꼭짓점 찾기
			int nearestHull = hull.MinBy(h => Dist(pts[h], pts[startIndex]));
			int hullStartPos = hull.IndexOf(nearestHull);

			// 3. Hull을 nearestHull 기준으로 회전
			hull = hull.Skip(hullStartPos).Concat(hull.Take(hullStartPos)).ToList();

			// 4. 내부 점들을 각 hull edge에 배정
			var interior = Enumerable.Range(0, pts.Count).Where(i => !hullSet.Contains(i)).ToList();
			var edgeGroups = hull.ToDictionary(h => h, _ => new List<(double t, int idx)>());

			foreach (int ip in interior)
			{
				double minDist = double.MaxValue;
				int bestEdge = hull[0];
				double bestT = 0;

				for (int e = 0; e < hull.Count; e++)
				{
					int a = hull[e], b = hull[(e + 1) % hull.Count];
					var (d, t) = DistToSegment(pts[ip], pts[a], pts[b]);
					if (d < minDist) { minDist = d; bestEdge = a; bestT = t; }
				}
				edgeGroups[bestEdge].Add((bestT, ip));
			}

			// 5. Hull 순서대로 순회하며 내부 점 삽입
			var result = new List<int>();
			foreach (int h in hull)
			{
				result.Add(h);
				result.AddRange(edgeGroups[h].OrderBy(x => x.t).Select(x => x.idx));
			}

			// 6. startIndex가 내부 점인 경우 맨 앞으로 이동
			int si = result.IndexOf(startIndex);
			if (si > 0)
				result = result.Skip(si).Concat(result.Take(si)).ToList();

			return result;
		}

		/// <summary>
		/// Andrew's monotone chain으로 Convex Hull 꼭짓점 인덱스를 반환합니다.
		/// </summary>
		private List<int> ConvexHullIndices(List<Point2d> pts, bool clockwise)
		{
			int n = pts.Count;
			if (n < 3) return Enumerable.Range(0, n).ToList();

			var sorted = Enumerable.Range(0, n)
				.OrderBy(i => pts[i].X).ThenBy(i => pts[i].Y).ToList();

			var lower = new List<int>();
			foreach (int i in sorted)
			{
				while (lower.Count >= 2 && Cross(pts[lower[lower.Count - 2]], pts[lower[lower.Count - 1]], pts[i]) <= 0)
					lower.RemoveAt(lower.Count - 1);
				lower.Add(i);
			}

			var upper = new List<int>();
			foreach (int i in Enumerable.Reverse(sorted))
			{
				while (upper.Count >= 2 && Cross(pts[upper[upper.Count - 2]], pts[upper[upper.Count - 1]], pts[i]) <= 0)
					upper.RemoveAt(upper.Count - 1);
				upper.Add(i);
			}

			lower.RemoveAt(lower.Count - 1);
			upper.RemoveAt(upper.Count - 1);
			lower.AddRange(upper); // CCW 순서

			if (clockwise)
				lower.Reverse();

			return lower;
		}

		private double Cross(Point2d O, Point2d A, Point2d B)
			=> (A.X - O.X) * (B.Y - O.Y) - (A.Y - O.Y) * (B.X - O.X);

		private (double dist, double t) DistToSegment(Point2d p, Point2d a, Point2d b)
		{
			double dx = b.X - a.X, dy = b.Y - a.Y;
			double lenSq = dx * dx + dy * dy;
			double t = lenSq < 1e-10 ? 0 : Math.Max(0, Math.Min(1, ((p.X - a.X) * dx + (p.Y - a.Y) * dy) / lenSq));
			double px = a.X + t * dx, py = a.Y + t * dy;
			return (Dist(p, new Point2d(px, py)), t);
		}

		private double Dist(Point2d a, Point2d b)
		{
			double dx = a.X - b.X, dy = a.Y - b.Y;
			return Math.Sqrt(dx * dx + dy * dy);
		}

		/// <summary>
		/// SaveFileDialog으로 저장 경로를 받습니다.
		/// </summary>
		private string GetSavePath()
		{
			var dlg = new SaveFileDialog
			{
				Title = "Excel 파일 저장",
				Filter = "Excel 파일 (*.xlsx)|*.xlsx",
				DefaultExt = "xlsx",
				FileName = "블록별 지표면 표고.xlsx",
			};
			return dlg.ShowDialog() == true ? dlg.FileName : null;
		}

		/// <summary>
		/// 블록별 지표면 표고 데이터를 Excel로 내보냅니다.
		/// </summary>
		private void ExportToExcel(
			string savePath,
			List<BlockReference> blockRefs,
			List<TinSurface> surfaces,
			double[][] elevations,
			List<int> sortedIndices)
		{
			int totalCols = 3 + surfaces.Count;

			using var wb = new XLWorkbook();
			var ws = wb.Worksheets.Add("블록별 지표면 표고");

			// ── 1행: 타이틀 ──────────────────────────────────────
			var titleRange = ws.Range(1, 1, 1, totalCols);
			titleRange.Merge();
			titleRange.Style.Fill.BackgroundColor = XLColor.Yellow;
			titleRange.Style.Font.Bold = true;
			titleRange.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
			ws.Cell(1, 1).Value = "블록별 지표면 표고";

			// ── 2행: 헤더 ────────────────────────────────────────
			var headerRange = ws.Range(2, 1, 2, totalCols);
			headerRange.Style.Font.Bold = true;
			headerRange.Style.Fill.BackgroundColor = XLColor.Yellow;
			headerRange.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

			ws.Cell(2, 1).Value = "블록명";
			ws.Cell(2, 2).Value = "X";
			ws.Cell(2, 3).Value = "Y";
			for (int j = 0; j < surfaces.Count; j++)
				ws.Cell(2, 4 + j).Value = $"{surfaces[j].Name} Z";

			// ── 3행~: 데이터 ──────────────────────────────────────
			for (int row = 0; row < sortedIndices.Count; row++)
			{
				int bi = sortedIndices[row];
				BlockReference br = blockRefs[bi];
				int xlRow = 3 + row;

				ws.Cell(xlRow, 1).Value = row + 1;
				ws.Cell(xlRow, 2).Value = Math.Round(br.Position.X, 3);
				ws.Cell(xlRow, 3).Value = Math.Round(br.Position.Y, 3);
				for (int j = 0; j < surfaces.Count; j++)
				{
					double elevation = elevations[bi][j];
					if (!double.IsNaN(elevation))
						ws.Cell(xlRow, 4 + j).Value = Math.Round(elevation, 3);
				}
			}

			int lastRow = 2 + sortedIndices.Count;

			// 전체 범위 스타일
			var usedRange = ws.Range(1, 1, lastRow, totalCols);
			usedRange.Style.Font.FontName = "맑은 고딕";
			usedRange.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
			usedRange.Style.Border.TopBorder = XLBorderStyleValues.Thin;
			usedRange.Style.Border.BottomBorder = XLBorderStyleValues.Thin;
			usedRange.Style.Border.LeftBorder = XLBorderStyleValues.Thin;
			usedRange.Style.Border.RightBorder = XLBorderStyleValues.Thin;
			usedRange.Style.Border.InsideBorder = XLBorderStyleValues.Thin;

			// 열 너비: 헤더와 데이터 중 최대 문자 수 기반으로 설정
			for (int c = 1; c <= totalCols; c++)
			{
				int maxLen = 0;
				for (int r = 2; r <= lastRow; r++)
				{
					string cellText = ws.Cell(r, c).Value.ToString();
					if (cellText.Length > maxLen) maxLen = cellText.Length;
				}

				// 한글 포함 고려: 기본 너비 단위 * 1.6 + 여유
				ws.Column(c).Width = Math.Max(8, maxLen * 1.6 + 2);

				//ws.Column(c).AdjustToContents(); // 내용에 맞게 자동 조정 (너비가 너무 커지는 경우는 수동으로 설정한 너비가 적용됨)
			}

			wb.SaveAs(savePath);
		}
	}
}
