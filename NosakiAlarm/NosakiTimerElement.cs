using System;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using Sakuno.KanColle.Amatsukaze.Game.Models;

namespace Sakuno.KanColle.Amatsukaze.Plugin.NosakiAlarm
{
    /// <summary>
    /// The compact [food icon] mm:ss / mm:ss replacement element shown in an
    /// eligible Nosaki fleet's overview row. The row's normal status control
    /// is collapsed while this element is visible and restored when hidden.
    /// </summary>
    internal sealed class NosakiTimerElement : StackPanel
    {
        internal static Func<FrameworkElement> IconFactory = CreateDefaultIcon;

        internal readonly TextBlock TimerText;
        internal FrameworkElement HiddenContent;

        internal NosakiTimerElement()
        {
            Orientation = Orientation.Horizontal;
            HorizontalAlignment = HorizontalAlignment.Center;
            VerticalAlignment = VerticalAlignment.Center;
            Visibility = Visibility.Collapsed;
            ToolTip = "野埼给粮：15分钟（需要时显示30分钟）";

            var icon = CreateIcon();
            if (icon != null)
            {
                icon.Margin = new Thickness(0, 0, 5, 0);
                icon.VerticalAlignment = VerticalAlignment.Center;
                Children.Add(icon);
            }

            TimerText = new TextBlock
            {
                FontSize = 14,
                VerticalAlignment = VerticalAlignment.Center,
                Text = "--:--:--",
            };
            Children.Add(TimerText);
        }

        internal void SetRemaining(TimeSpan first, TimeSpan second, bool showSecond)
        {
            TimerText.Text = showSecond
                ? FormatRemaining(first) + " / " + FormatRemaining(second)
                : FormatRemaining(first);
        }

        internal static string FormatRemaining(TimeSpan remaining)
        {
            if (remaining < TimeSpan.Zero)
                remaining = TimeSpan.Zero;
            return remaining.ToString(@"hh\:mm\:ss", CultureInfo.InvariantCulture);
        }

        static FrameworkElement CreateIcon()
        {
            var factory = IconFactory;
            if (factory == null)
                return null;
            try
            {
                return factory();
            }
            catch (Exception exception)
            {
                NosakiAlarmLog.WriteOnce("nosaki-icon", "Creating Nosaki timer icon failed: " + exception);
                return null;
            }
        }

        static FrameworkElement CreateDefaultIcon()
        {
            return new Sakuno.KanColle.Amatsukaze.Controls.EquipmentIcon
            {
                // ING's EquipmentIconType 34 = CombatProvisions.
                Type = EquipmentIconType.CombatProvisions,
                Width = 18,
                Height = 18,
            };
        }
    }
}
