using Civil3dFeatureTest.Ribbon;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Civil3dFeatureTest.Menu
{
    [RibbonMenuItem(8)]
    internal class MenuButtonUtility : MenuButton
    {
        public MenuButtonUtility() : base("유틸리티", Icons.TEST.ToBitmap(), Icons.TEST.ToBitmap()) { }
        protected override void SetItems()
        {
            AddCommandMenuItem(Items, "모델분할저장", Icons.TEST.ToBitmap(), Icons.TEST.ToBitmap(), "SolidSplitExtractCommand");
        }
    }
}
