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
                Text = "TabLayout",
                FontSize = 16,
                FontWeight = FontWeights.Bold,
                Margin = new Thickness(0, 0, 0, 4),
            });

            panel.Children.Add(new TextBlock
            {
                Text = "只影响出击 Tab 的界面布局；主界面、其他 Tab 和 ING 的全局布局设置不变。",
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
        }
    }
}
