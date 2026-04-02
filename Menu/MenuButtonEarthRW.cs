using Civil3dFeatureTest.Ribbon;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Civil3dFeatureTest.Menu
{
    [RibbonMenuItem(5)]
    internal class MenuButtonEarthRW : MenuButton
    {
        public MenuButtonEarthRW() : base("보강토옹벽", Icons.TEST.ToBitmap(), Icons.TEST.ToBitmap()) { }
        protected override void SetItems()
        {
            AddCommandMenuItem(Items, "전개도 : 블럭 및 그리드 연장", Icons.TEST.ToBitmap(), Icons.TEST.ToBitmap(), "ERWDCommand");
        }
    }
}
