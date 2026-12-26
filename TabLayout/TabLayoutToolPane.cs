using System;
using System.Windows;
using System.Windows.Controls;

namespace Sakuno.KanColle.Amatsukaze.Plugin.TabLayout
{
    /// <summary>
    /// The Tools -> "TabLayout" page. The A/B value and the remembered right
    /// dock are stored in ING's DataStore and take effect immediately.
    /// </summary>
    internal sealed class TabLayoutToolPane : UserControl
    {
        readonly TextBlock _dockStatus;
        readonly TextBlock _toolStatus;
        readonly SortieTabDockController _dockController;

        public TabLayoutToolPane()
        {
            var layoutController = SortieTabLayoutController.Instance;
            var currentMode = layoutController.Mode;
            _dockController = SortieTabDockController.Instance;

            var panel = new StackPanel
            {
                Margin = new Thickness(12),
            };

            panel.Children.Add(new TextBlock
            {
                Text = "布局记忆",
                FontSize = 16,
                FontWeight = FontWeights.Bold,
                Margin = new Thickness(0, 0, 0, 4),
            });

            panel.Children.Add(new TextBlock
            {
                Text = "出击 Tab 的 A/B 布局只影响出击 Tab 的内容；右侧停靠和侧栏工具记忆只记录你手动摆好的位置与宽度，不修改 ING 的全局布局设置。",
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 0, 0, 12),
            });

            panel.Children.Add(new TextBlock
            {
                Text = "出击 Tab 使用",
                FontSize = 14,
                FontWeight = FontWeights.Bold,
                Margin = new Thickness(0, 0, 0, 4),
            });

            var groupName = "SortieTabLayoutMode_" + Guid.NewGuid().ToString("N");

            var horizontal = CreateRadioButton(
                "A. 横版布局",
                SortieTabLayoutMode.Horizontal,
                currentMode == SortieTabLayoutMode.Horizontal,
                groupName);
            var vertical = CreateRadioButton(
                "B. 竖版布局",
                SortieTabLayoutMode.Vertical,
                currentMode == SortieTabLayoutMode.Vertical,
                groupName);

            panel.Children.Add(horizontal);
            panel.Children.Add(vertical);

            panel.Children.Add(new TextBlock
            {
                Text = "设置会自动保存并立即生效。",
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 8, 0, 14),
            });

            panel.Children.Add(new TextBlock
            {
                Text = "启动时恢复出击 Tab 停靠",
                FontSize = 14,
                FontWeight = FontWeights.Bold,
                Margin = new Thickness(0, 0, 0, 4),
            });

            _dockStatus = new TextBlock
            {
                Text = _dockController.GetStatusText(),
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 0, 0, 6),
            };
            panel.Children.Add(_dockStatus);

            panel.Children.Add(new TextBlock
            {
                Text = "首次先把出击 Tab 拖到右侧并调整好宽度，插件会自动记住；以后启动会自动恢复同样的右侧停靠和宽度。把出击 Tab 拖回下方游戏信息标签栏后会清除记录。",
                TextWrapping = TextWrapping.Wrap,
            });

            panel.Children.Add(new TextBlock
            {
                Text = "启动时恢复侧栏工具",
                FontSize = 14,
                FontWeight = FontWeights.Bold,
                Margin = new Thickness(0, 14, 0, 4),
            });

            _toolStatus = new TextBlock
            {
                Text = _dockController.GetToolDockStatusText(),
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 0, 0, 6),
            };
            panel.Children.Add(_toolStatus);

            panel.Children.Add(new TextBlock
            {
                Text = "打开工具页后把工具标签拖到右侧分栏并保持打开，插件会记住；下次启动会自动重新打开这些工具。工具和出击 Tab 在同一个右侧分栏时会一起恢复；只停靠工具也可以。把工具拖回下方标签栏或关闭后，会从记录中移除。",
                TextWrapping = TextWrapping.Wrap,
            });

            horizontal.Checked += OnModeChecked;
            vertical.Checked += OnModeChecked;
            _dockController.StateChanged += OnDockStateChanged;

            Content = new ScrollViewer
            {
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
                Content = panel,
            };
        }

        static RadioButton CreateRadioButton(
            string text,
            SortieTabLayoutMode mode,
            bool isChecked,
            string groupName)
        {
            return new RadioButton
            {
                Content = new TextBlock
                {
                    Text = text,
                    TextWrapping = TextWrapping.Wrap,
                },
                Tag = mode,
                IsChecked = isChecked,
                GroupName = groupName,
                Margin = new Thickness(0, 4, 0, 0),
            };
        }

        static void OnModeChecked(object sender, RoutedEventArgs e)
        {
            var button = sender as RadioButton;
            if (button == null)
                return;

            if (!(button.Tag is SortieTabLayoutMode))
                return;

            SortieTabLayoutController.Instance.SetMode((SortieTabLayoutMode)button.Tag);
        }

        void OnDockStateChanged(object sender, EventArgs e)
        {
            _dockStatus.Text = _dockController.GetStatusText();
            _toolStatus.Text = _dockController.GetToolDockStatusText();
        }
    }
}
