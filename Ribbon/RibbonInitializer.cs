using Autodesk.Windows;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;

namespace Civil3dFeatureTest.Ribbon
{
    public class RibbonInitializer
    {
        public static void InitializeMenu(string tabTitle = "KGStructure", string tabId = "KGStructureMenuTap")
        {
            RibbonControl ribbon = Autodesk.Windows.ComponentManager.Ribbon;
            RibbonTab tab = new RibbonTab();

            tab.Title = tabTitle;
            tab.Id = tabId;
            ribbon.Tabs.Add(tab);

            RibbonPanelSource ribbonPanelSource = new RibbonPanelSource
            {
                Title = tabTitle
            };

            IEnumerable<RibbonButton> menuButtons = GetMenuButtons();

            foreach (RibbonButton menuButton in menuButtons)
            {
                ribbonPanelSource.Items.Add(menuButton);
                ribbonPanelSource.Items.Add(new RibbonSeparator());
            }

            RibbonPanel ribbonPanel = new RibbonPanel();
            ribbonPanel.Source = ribbonPanelSource;

            tab.Panels.Add(ribbonPanel);

            ribbon.UpdateLayout();
        }

        public static void RegenMenu(string tabTitle = "KGEarth", string tabId = "KGEarth_Tab")
        {
            RibbonControl ribbon = Autodesk.Windows.ComponentManager.Ribbon;
            RibbonTab tab = ribbon.Tabs.Cast<RibbonTab>().FirstOrDefault(p => p.Title == tabTitle);
            if (tab == null)
            {
                InitializeMenu(tabTitle, tabId);
                return;
            }
            RibbonPanel ribbonPanel = tab.Panels.Cast<RibbonPanel>().FirstOrDefault(p => p.Source.Title == tabTitle);
            if (ribbonPanel == null)
            {
                InitializeMenu(tabTitle, tabId);
                return;
            }
            RibbonPanelSource ribbonPanelSource = ribbonPanel.Source;
            IEnumerable<RibbonButton> menuButtons = GetMenuButtons();
            ribbonPanelSource.Items.Clear();
            foreach (RibbonButton menuButton in menuButtons)
            {
                ribbonPanelSource.Items.Add(menuButton);
                ribbonPanelSource.Items.Add(new RibbonSeparator());
            }
            ribbon.UpdateLayout();
        }

        private static IEnumerable<RibbonButton> GetMenuButtons()
        {
            List<RibbonButton> menuButtons = new List<RibbonButton>();
            Type[] arr = Assembly.GetExecutingAssembly().GetTypes();

            foreach (Type type in Assembly.GetExecutingAssembly().GetTypes())
            {
                // MenuAttribute를 가진 클래스인지 확인
                var menuAttr = type.GetCustomAttribute<RibbonMenuItemAttribute>();
                if (menuAttr != null && typeof(RibbonButton).IsAssignableFrom(type))
                {
                    // 인스턴스 생성 및 추가
                    if (Activator.CreateInstance(type) is RibbonButton menuProvider)
                    {
                        menuButtons.Add(menuProvider);
                    }
                }
            }

            return menuButtons.OrderBy(p => p.GetType().GetCustomAttribute<RibbonMenuItemAttribute>().Index);
        }
    }
}
