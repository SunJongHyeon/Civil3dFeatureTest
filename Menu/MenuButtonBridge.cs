using Civil3dFeatureTest.Ribbon;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Civil3dFeatureTest.Menu
{
    [RibbonMenuItem(0)]
    internal class MenuButtonBridge : MenuButton
    {
        public MenuButtonBridge() : base("교량공", Icons.TEST.ToBitmap(), Icons.TEST.ToBitmap()) { }
        protected override void SetItems()
        {
			AddCommandMenuItem(Items, "모델분할저장", Icons.TEST.ToBitmap(), Icons.TEST.ToBitmap(), "SolidSplitExtractCommand");
			AddCommandMenuItem(Items, "블록별 지표면 표고 추출", Icons.TEST.ToBitmap(), Icons.TEST.ToBitmap(), "ExportSurfaceElevationByBlockCommand");
		}
    }
}
