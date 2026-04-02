using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.EditorInput;
using Autodesk.AutoCAD.Runtime;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;

namespace Civil3dFeatureTest
{
    public class SolidSplitExtraction
    {
        [CommandMethod("SolidSplitExtractCommand")]
        public void SolidSplitExtract()
        {
            Document doc = Application.DocumentManager.MdiActiveDocument;
            Database db = doc.Database;
            Editor ed = doc.Editor;

            // 현재 도면 경로 확인
            string dwgPath = db.Filename;
            if (string.IsNullOrEmpty(dwgPath) || !File.Exists(dwgPath))
            {
                ed.WriteMessage("\n오류: 현재 도면이 저장되지 않았습니다. 먼저 도면을 저장하세요.");
                return;
            }

            string dwgDir = Path.GetDirectoryName(dwgPath);
            string dwgName = Path.GetFileNameWithoutExtension(dwgPath);

            // 출력 디렉터리: 도면 경로/도면명/
            string outputDir = Path.Combine(dwgDir, dwgName);

            // 이미 존재하는 경우 내용 전체 삭제 후 재생성
            if (Directory.Exists(outputDir))
            {
                ed.WriteMessage($"\n기존 디렉터리 초기화: {outputDir}");
                Directory.Delete(outputDir, recursive: true);
            }
            Directory.CreateDirectory(outputDir);
            ed.WriteMessage($"\n출력 디렉터리 생성: {outputDir}");

            using (Transaction tr = db.TransactionManager.StartTransaction())
            {
                try
                {
                    // ModelSpace에서 Solid3d / 비-Solid3d 객체 분류
                    var solidIds = new List<ObjectId>();
                    var nonSolidIds = new List<ObjectId>();

                    BlockTable bt = tr.GetObject(db.BlockTableId, OpenMode.ForRead) as BlockTable;
                    BlockTableRecord modelSpace = tr.GetObject(bt[BlockTableRecord.ModelSpace], OpenMode.ForRead) as BlockTableRecord;

                    foreach (ObjectId id in modelSpace)
                    {
                        DBObject obj = tr.GetObject(id, OpenMode.ForRead);
                        if (obj is Solid3d)
                            solidIds.Add(id);
                        else
                            nonSolidIds.Add(id);
                    }

                    if (solidIds.Count == 0)
                    {
                        ed.WriteMessage("\n도면에서 Solid3d 객체를 찾을 수 없습니다.");
                        tr.Commit();
                        return;
                    }

                    ed.WriteMessage($"\n발견된 Solid3d 객체 수: {solidIds.Count}");
                    ed.WriteMessage($"\n기준 객체(비-Solid3d) 수: {nonSolidIds.Count}");

                    // 각 Solid3d를 별도 DWG 파일로 저장 (기준 객체 함께 포함)
                    int index = 1;
                    foreach (ObjectId solidId in solidIds)
                    {
                        string fileName = $"{dwgName}-Solid{index}.dwg";
                        string fullPath = Path.Combine(outputDir, fileName);

                        // 현재 Solid3d + 모든 비-Solid3d 객체를 함께 복제
                        var exportIds = new ObjectIdCollection(nonSolidIds.ToArray());
                        exportIds.Add(solidId);

                        ExportObjectsToFile(db, exportIds, fullPath);

                        ed.WriteMessage($"\n  [{index}/{solidIds.Count}] 저장 완료: {fileName}");
                        index++;
                    }

                    tr.Commit();
                }
                catch (System.Exception ex)
                {
                    ed.WriteMessage($"\n오류 발생: {ex.Message}");
                    tr.Abort();
                }
            }

            ed.WriteMessage($"\n\n솔리드 분할 추출 완료. 출력 경로: {outputDir}");

            // 추출 완료 후 탐색기에서 디렉터리 열기
            Process.Start("explorer.exe", outputDir);
        }

        private void ExportObjectsToFile(Database sourceDb, ObjectIdCollection ids, string outputPath)
        {
            using (Database newDb = new Database(true, true))
            {
                // 원본 도면의 단위/축척/측정 설정 복사
                CopyDatabaseSettings(sourceDb, newDb);

                using (IdMapping idMap = new IdMapping())
                {
                    sourceDb.WblockCloneObjects(
                        ids,
                        newDb.CurrentSpaceId,
                        idMap,
                        DuplicateRecordCloning.Ignore,
                        false
                    );
                }

                newDb.SaveAs(outputPath, DwgVersion.Current);
            }
        }

        private void CopyDatabaseSettings(Database src, Database dst)
        {
            // 단위 설정
            dst.Insunits = src.Insunits;       // 삽입 단위 (mm, m, inch 등)
            dst.Measurement = src.Measurement;     // 측정 시스템 (Metric / Imperial)
            dst.Lunits = src.Lunits;          // 선형 단위 형식
            dst.Luprec = src.Luprec;          // 선형 단위 정밀도
            dst.Aunits = src.Aunits;          // 각도 단위 형식
            dst.Auprec = src.Auprec;          // 각도 단위 정밀도

            // 선/점 표시
            dst.Ltscale = src.Ltscale;         // 선종류 축척
            dst.Pdmode = src.Pdmode;          // 점 표시 모드
            dst.Pdsize = src.Pdsize;          // 점 표시 크기

            // 도면 한계 및 좌표계
            dst.Extmin = src.Extmin;
            dst.Extmax = src.Extmax;
            dst.Limmin = src.Limmin;
            dst.Limmax = src.Limmax;

            // 텍스트 스타일 기본값
            dst.Textsize = src.Textsize;
        }
    }
}
