using System;
using System.Windows;
using System.Windows.Controls;

namespace Sakuno.KanColle.Amatsukaze.Plugin.ShipAndFleetAdvancedStatus
{
    /// <summary>
    /// Tools -> "更多参数" page. Every display item has an independent switch;
    /// all items default to enabled and changes are persisted immediately.
    /// </summary>
    internal sealed class ShipAndFleetAdvancedStatusToolPane : UserControl
    {
        internal ShipAndFleetAdvancedStatusToolPane()
        {
            Background = System.Windows.Media.Brushes.Transparent;
            Focusable = true;

            var panel = new StackPanel
            {
                Margin = new Thickness(12),
            };

            panel.Children.Add(new TextBlock
            {
                Text = "更多参数",
                FontSize = 16,
                FontWeight = FontWeights.Bold,
                Margin = new Thickness(0, 0, 0, 8),
            });

            panel.Children.Add(new TextBlock
            {
                Text = "以下是本插件添加的显示项目，默认全部开启。取消勾选后对应项目会立即隐藏；设置自动保存，重启 ING 后保留。",
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 0, 0, 10),
            });

            AddSection(
                panel,
                "单舰行",
                new[]
                {
                    ShipCapabilityDisplayItem.OpeningAsw,
                    ShipCapabilityDisplayItem.AntiAirCutIn,
                    ShipCapabilityDisplayItem.RocketBarrage,
                    ShipCapabilityDisplayItem.Range,
                });

            AddSection(
                panel,
                "舰队顶部",
                new[]
                {
                    ShipCapabilityDisplayItem.ContactRate,
                    ShipCapabilityDisplayItem.NightContactRate,
                    ShipCapabilityDisplayItem.FleetAntiAirCutIn,
                    ShipCapabilityDisplayItem.Smoke,
                });

            AddSection(
                panel,
                "总属性值下拉",
                new[]
                {
                    ShipCapabilityDisplayItem.TransportPower,
                    ShipCapabilityDisplayItem.TransportPowerVehicle,
                });

            Content = new ScrollViewer
            {
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
                CanContentScroll = false,
                Content = panel,
            };
        }

        void AddSection(StackPanel panel, string title, ShipCapabilityDisplayItem[] items)
        {
            panel.Children.Add(new TextBlock
            {
                Text = title,
                FontSize = 14,
                FontWeight = FontWeights.Bold,
                Margin = new Thickness(0, 8, 0, 4),
            });

            for (var i = 0; i < items.Length; i++)
            {
                var item = items[i];
                var checkBox = new CheckBox
                {
                    Content = ShipAndFleetAdvancedStatusSettings.GetDisplayName(item),
                    Tag = item,
                    IsChecked = ShipAndFleetAdvancedStatusSettings.Instance.IsEnabled(item),
                    Margin = new Thickness(0, 0, 0, 4),
                };
                checkBox.Checked += OnItemChanged;
                checkBox.Unchecked += OnItemChanged;
                panel.Children.Add(checkBox);
            }
        }

        void OnItemChanged(object sender, RoutedEventArgs e)
        {
            var checkBox = sender as CheckBox;
            if (checkBox == null)
                return;
            if (!(checkBox.Tag is ShipCapabilityDisplayItem))
                return;

            var item = (ShipCapabilityDisplayItem)checkBox.Tag;
            if (!ShipAndFleetAdvancedStatusSettings.Instance.SetEnabled(item, checkBox.IsChecked == true))
                return;

            FleetCapabilityController.Instance.RefreshNow();
        }
    }
}
