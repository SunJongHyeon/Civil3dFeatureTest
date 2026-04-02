using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.Runtime;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;

namespace Civil3dFeatureTest.Menu
{

    public class LISPTestCommand
    {
        [CommandMethod("LISPTest1")]
        public void LISPTest()
        {
            Document doc = Autodesk.AutoCAD.ApplicationServices.Core.Application.DocumentManager.MdiActiveDocument;

            // 1) LISP 경로 (DLL 옆에 Lisp 폴더에 둔다고 가정)
            string dllDir = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
            string lspPath = Path.Combine(dllDir, "Lisp", "3d2d.lsp");

            // AutoLISP는 / 경로가 안전함(한글/이스케이프 이슈 줄이기)
            lspPath = lspPath.Replace("\\", "/");

            // 2) 로드 + 실행 (마지막 공백 중요)
            string cmd = $"(load \"{lspPath}\") 3d2d ";
            doc.SendStringToExecute(cmd, true, false, true);
        }

        [CommandMethod("EXPROCKBOLTCommand")]
        public void EXPROCKBOLT()
        {
            Document doc = Autodesk.AutoCAD.ApplicationServices.Core.Application.DocumentManager.MdiActiveDocument;

            // 1) LISP 경로 (DLL 옆에 Lisp 폴더에 둔다고 가정)
            string dllDir = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
            string lspPath = Path.Combine(dllDir, "Lisp", "EXPROCKBOLT.lsp");

            // AutoLISP는 / 경로가 안전함(한글/이스케이프 이슈 줄이기)
            lspPath = lspPath.Replace("\\", "/");

            // 2) 로드 + 실행 (마지막 공백 중요)
            string cmd = $"(load \"{lspPath}\") EXPROCKBOLT ";
            doc.SendStringToExecute(cmd, true, false, true);
        }

        [CommandMethod("MDXYCommand")]
        public void MDXY()
        {
            Document doc = Autodesk.AutoCAD.ApplicationServices.Core.Application.DocumentManager.MdiActiveDocument;

            // 1) LISP 경로 (DLL 옆에 Lisp 폴더에 둔다고 가정)
            string dllDir = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
            string lspPath = Path.Combine(dllDir, "Lisp", "MDXY.lsp");

            // AutoLISP는 / 경로가 안전함(한글/이스케이프 이슈 줄이기)
            lspPath = lspPath.Replace("\\", "/");

            // 2) 로드 + 실행 (마지막 공백 중요)
            string cmd = $"(load \"{lspPath}\") MDXY ";
            doc.SendStringToExecute(cmd, true, false, true);
        }

        [CommandMethod("PILEZCommand")]
        public void PILEZ()
        {
            Document doc = Autodesk.AutoCAD.ApplicationServices.Core.Application.DocumentManager.MdiActiveDocument;

            // 1) LISP 경로 (DLL 옆에 Lisp 폴더에 둔다고 가정)
            string dllDir = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
            string lspPath = Path.Combine(dllDir, "Lisp", "PILEZ.lsp");
            //
            // AutoLISP는 / 경로가 안전함(한글/이스케이프 이슈 줄이기)
            lspPath = lspPath.Replace("\\", "/");

            // 2) 로드 + 실행 (마지막 공백 중요)
            string cmd = $"(load \"{lspPath}\") PILEZ ";
            doc.SendStringToExecute(cmd, true, false, true);
        }

        [CommandMethod("PILECSVCommand")]
        public void PILECSVCommand()
        {
            Document doc = Autodesk.AutoCAD.ApplicationServices.Core.Application.DocumentManager.MdiActiveDocument;

            // 1) LISP 경로 (DLL 옆에 Lisp 폴더에 둔다고 가정)
            string dllDir = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
            string lspPath = Path.Combine(dllDir, "Lisp", "PILECSV.lsp");

            // AutoLISP는 / 경로가 안전함(한글/이스케이프 이슈 줄이기)
            lspPath = lspPath.Replace("\\", "/");

            // 2) 로드 + 실행 (마지막 공백 중요)
            string cmd = $"(load \"{lspPath}\") PILECSV ";
            doc.SendStringToExecute(cmd, true, false, true);
        }

        [CommandMethod("PZNUMXCommand")]
        public void PZNUMX()
        {
            Document doc = Autodesk.AutoCAD.ApplicationServices.Core.Application.DocumentManager.MdiActiveDocument;

            // 1) LISP 경로 (DLL 옆에 Lisp 폴더에 둔다고 가정)
            string dllDir = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
            string lspPath = Path.Combine(dllDir, "Lisp", "PZNUMX.lsp");

            // AutoLISP는 / 경로가 안전함(한글/이스케이프 이슈 줄이기)
            lspPath = lspPath.Replace("\\", "/");

            // 2) 로드 + 실행 (마지막 공백 중요)
            string cmd = $"(load \"{lspPath}\") PZNUMX ";
            doc.SendStringToExecute(cmd, true, false, true);
        }

        [CommandMethod("WALEZCommand")]
        public void WALER_CSV()
        {
            Document doc = Autodesk.AutoCAD.ApplicationServices.Core.Application.DocumentManager.MdiActiveDocument;

            // 1) LISP 경로 (DLL 옆에 Lisp 폴더에 둔다고 가정)
            string dllDir = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
            string lspPath = Path.Combine(dllDir, "Lisp", "WALER_CSV.lsp");

            // AutoLISP는 / 경로가 안전함(한글/이스케이프 이슈 줄이기)
            lspPath = lspPath.Replace("\\", "/");

            // 2) 로드 + 실행 (마지막 공백 중요)
            string cmd = $"(load \"{lspPath}\") WALER_CSV ";
            doc.SendStringToExecute(cmd, true, false, true);
        }

    }
}
