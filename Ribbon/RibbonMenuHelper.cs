using Autodesk.Windows;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Media.Imaging;

namespace Civil3dFeatureTest.Ribbon
{
    public class RibbonMenuHelper
    {
        public static RibbonMenuItem CreateMenuItem(string text, Bitmap img, Bitmap largeImg)
        {
            RibbonMenuItem item = new RibbonMenuItem
            {
                Size = RibbonItemSize.Large,
                ShowText = true,
                Text = text,
                IsEnabled = true,
                ShowImage = true,
                Image = TryGetBitmap(img),
                LargeImage = TryGetBitmap(largeImg)
            };
            return item;
        }

        public static RibbonMenuItem CreateCommandMenuItem(string text, Bitmap img, Bitmap largeImg, string command)
        {
            RibbonMenuItem item = CreateMenuItem(text, img, largeImg);
            item.CommandHandler = new RibbonCommandExecutor(command);
            return item;
        }

        public static BitmapImage TryGetBitmap(Bitmap bitmap)
        {
            return BitmapImageHelper.ConvertToBitmapImage(bitmap);
        }
    }
}
