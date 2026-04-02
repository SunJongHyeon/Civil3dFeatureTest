using Autodesk.Windows;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Civil3dFeatureTest.Ribbon
{
    /// <summary>
    /// 하위 메뉴를 가지는 리본버튼
    /// </summary>
    public abstract class MenuButton : RibbonMenuButton
    {
        protected MenuButton()
        {
            this.ShowText = true;
            ConfigureMenuButton();
            SetItems();
        }
        protected MenuButton(string text, Bitmap img, Bitmap largeImg)
        {
            this.Text = text;
            this.ShowText = true;
            this.Image = RibbonMenuHelper.TryGetBitmap(img);
            this.LargeImage = RibbonMenuHelper.TryGetBitmap(largeImg);

            ConfigureMenuButton();
            SetItems();
        }

        protected virtual void ConfigureMenuButton()
        {
            this.IsSplit = false;
            this.IsSynchronizedWithCurrentItem = false;
            this.ListButtonStyle = Autodesk.Private.Windows.RibbonListButtonStyle.MenuButton;
            this.Orientation = System.Windows.Controls.Orientation.Vertical;
            this.Size = RibbonItemSize.Large;
            this.ShowImage = true;
        }

        protected abstract void SetItems();

        protected RibbonMenuItem AddMenuItem(RibbonItemCollection items, string text, Bitmap img, Bitmap largeImg)
        {
            RibbonMenuItem item = RibbonMenuHelper.CreateMenuItem(text, img, largeImg);
            items.Add(item);
            return item;
        }

        protected RibbonMenuItem AddCommandMenuItem(RibbonItemCollection items, string text, Bitmap img, Bitmap largeImg, string command)
        {
            RibbonMenuItem item = RibbonMenuHelper.CreateCommandMenuItem(text, img, largeImg, command);
            items.Add(item);
            return item;
        }
    }
}
