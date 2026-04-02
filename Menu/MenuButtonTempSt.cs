using Civil3dFeatureTest.Ribbon;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Civil3dFeatureTest.Menu
{
    [RibbonMenuItem(7)]
    internal class MenuButtonTempSt : MenuButton
    {
        public MenuButtonTempSt() : base("가시설공", Icons.TEST.ToBitmap(), Icons.TEST.ToBitmap()) { }
        protected override void SetItems()
        {
            AddCommandMenuItem(Items, "말뚝 : 평면 좌표 및 회전값", Icons.TEST.ToBitmap(), Icons.TEST.ToBitmap(), "MDXYCommand");
            AddCommandMenuItem(Items, "말뚝 : 기준선 기반 말뚝 EL(형식1)", Icons.TEST.ToBitmap(), Icons.TEST.ToBitmap(), "PILEZCommand");
            AddCommandMenuItem(Items, "말뚝 : 기준선 기반 말뚝 EL(형식2)", Icons.TEST.ToBitmap(), Icons.TEST.ToBitmap(), "PILECSVCommand");
            AddCommandMenuItem(Items, "말뚝 : 암선 기반 EL", Icons.TEST.ToBitmap(), Icons.TEST.ToBitmap(), "PZNUMXCommand");
            AddCommandMenuItem(Items, "말뚝 : 지표면 표고 추출", Icons.TEST.ToBitmap(), Icons.TEST.ToBitmap(), "ExportSurfaceElevationByBlockCommand");
            AddCommandMenuItem(Items, "띠장 : 기준선 기반 EL 및 길이", Icons.TEST.ToBitmap(), Icons.TEST.ToBitmap(), "WALEZCommand");
            AddCommandMenuItem(Items, "락볼트 : 기준선 기반 EL", Icons.TEST.ToBitmap(), Icons.TEST.ToBitmap(), "EXPROCKBOLTCommand");
            AddCommandMenuItem(Items, "솔리드스플릿", Icons.TEST.ToBitmap(), Icons.TEST.ToBitmap(), "SolidSplitExtractCommand");
            
        }
    }
}
