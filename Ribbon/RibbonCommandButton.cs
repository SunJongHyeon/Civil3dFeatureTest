using Autodesk.Windows;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Civil3dFeatureTest.Ribbon
{
    public class RibbonCommandButton : RibbonButton
    {
        public RibbonCommandButton(string text, Bitmap img, Bitmap largeImg, string command)
        {
            this.Text = text;
            this.ShowText = true;
            this.Image = RibbonMenuHelper.TryGetBitmap(img);
            this.LargeImage = RibbonMenuHelper.TryGetBitmap(largeImg);

            this.Orientation = System.Windows.Controls.Orientation.Vertical;
            this.Size = RibbonItemSize.Large;
            this.ShowImage = true;

            this.CommandHandler = new RibbonCommandExecutor(command);
        }
    }
}
