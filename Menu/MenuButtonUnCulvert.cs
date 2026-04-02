using Civil3dFeatureTest.Ribbon;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Civil3dFeatureTest.Menu
{
    [RibbonMenuItem(2)]
    internal class MenuButtonUnderPass : MenuButton
    {
        public MenuButtonUnderPass() : base("지하차도공", Icons.TEST.ToBitmap(), Icons.TEST.ToBitmap()) { }
        protected override void SetItems()
        {
            AddCommandMenuItem(Items, "모델분할저장", Icons.TEST.ToBitmap(), Icons.TEST.ToBitmap(), "SolidSplitExtractCommand");
        }
    }
}
