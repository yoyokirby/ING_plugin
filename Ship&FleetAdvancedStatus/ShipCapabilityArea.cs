using Sakuno.KanColle.Amatsukaze.Game.Models;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;

namespace Sakuno.KanColle.Amatsukaze.Plugin.ShipAndFleetAdvancedStatus
{
    /// <summary>
    /// Reserved 2:1 (height:width) capability area for one FleetDetail row.
    /// Icons are packed at the bottom and ordered 1,2,3 from bottom to top.
    /// Two icons share the normal height; three trigger icons use the smaller
    /// fallback rows described by the plugin's UI requirements.
    /// </summary>
    internal sealed class ShipCapabilityArea : Grid
    {
        internal const double AreaWidth = 16;
        internal const double AreaHeight = 32;
        internal const double HorizontalSpacing = 2;

        string _lastKey;
        bool _hasLastResult;

        internal ShipCapabilityArea()
        {
            Width = AreaWidth;
            Height = AreaHeight;
            MinWidth = AreaWidth;
            MinHeight = AreaHeight;
            Margin = new Thickness(HorizontalSpacing, 0, HorizontalSpacing, 0);
            HorizontalAlignment = HorizontalAlignment.Center;
            VerticalAlignment = VerticalAlignment.Center;
            SnapsToDevicePixels = true;
            UseLayoutRounding = true;
            DataContextChanged += OnDataContextChanged;
            Loaded += OnLoaded;
        }

        void OnDataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
        {
            Refresh();
        }

        void OnLoaded(object sender, RoutedEventArgs e)
        {
            Refresh();
        }

        internal void Refresh()
        {
            try
            {
                var ship = DataContext as Ship;
                if (ship == null)
                {
                    if (_hasLastResult)
                        ClearIcons();
                    _hasLastResult = false;
                    _lastKey = null;
                    return;
                }

                var model = ShipCapabilityAdapter.Create(ship);
                if (model == null)
                    return;

                var result = ShipCapabilityCalculator.Calculate(model);
                var settings = ShipAndFleetAdvancedStatusSettings.Instance;
                var key = result.GetDisplayKey() + "|" +
                    (settings.IsEnabled(ShipCapabilityDisplayItem.OpeningAsw) ? "1" : "0") +
                    (settings.IsEnabled(ShipCapabilityDisplayItem.AntiAirCutIn) ? "1" : "0") +
                    (settings.IsEnabled(ShipCapabilityDisplayItem.RocketBarrage) ? "1" : "0");

                if (_hasLastResult && key == _lastKey)
                    return;

                _lastKey = key;
                _hasLastResult = true;
                BuildIcons(result);
            }
            catch (Exception exception)
            {
                var shipID = 0;
                var ship = DataContext as Ship;
                if (ship != null && ship.Info != null)
                    shipID = ship.Info.ID;

                ShipAndFleetAdvancedStatusLog.WriteOnce(
                    "refresh-" + shipID,
                    "Capability area refresh failed for ship " + shipID + ": " + exception);
            }
        }

        void ClearIcons()
        {
            Children.Clear();
            RowDefinitions.Clear();
            ColumnDefinitions.Clear();
        }

        internal static IList<ShipCapabilityKind> GetKindsBottomToTop(ShipCapabilityResult result)
        {
            if (result == null)
                return new List<ShipCapabilityKind>();
            return result.GetActiveKinds();
        }

        internal static EquipmentIconType GetIconType(ShipCapabilityKind kind)
        {
            switch (kind)
            {
                case ShipCapabilityKind.OpeningAsw:
                    return EquipmentIconType.Soner;
                case ShipCapabilityKind.AntiAirCutIn:
                    return EquipmentIconType.HighAngleGun;
                case ShipCapabilityKind.RocketBarrage:
                    return EquipmentIconType.AAGun;
                default:
                    return EquipmentIconType.None;
            }
        }

        internal static IList<ShipCapabilityKind> GetEnabledKinds(ShipCapabilityResult result)
        {
            var kinds = GetKindsBottomToTop(result);
            var settings = ShipAndFleetAdvancedStatusSettings.Instance;
            var filtered = new List<ShipCapabilityKind>();
            for (var i = 0; i < kinds.Count; i++)
            {
                var kind = kinds[i];
                if (settings.IsEnabled(GetDisplayItem(kind)))
                    filtered.Add(kind);
            }
            return filtered;
        }

        static ShipCapabilityDisplayItem GetDisplayItem(ShipCapabilityKind kind)
        {
            switch (kind)
            {
                case ShipCapabilityKind.OpeningAsw:
                    return ShipCapabilityDisplayItem.OpeningAsw;
                case ShipCapabilityKind.AntiAirCutIn:
                    return ShipCapabilityDisplayItem.AntiAirCutIn;
                case ShipCapabilityKind.RocketBarrage:
                    return ShipCapabilityDisplayItem.RocketBarrage;
                default:
                    return ShipCapabilityDisplayItem.OpeningAsw;
            }
        }

        internal void BuildIcons(ShipCapabilityResult result)
        {
            ClearIcons();

            var kinds = GetEnabledKinds(result);
            if (kinds.Count == 0)
                return;

            var rowCount = kinds.Count == 3 ? 3 : 2;
            for (var i = 0; i < rowCount; i++)
                RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

            var iconHeight = AreaHeight / rowCount;

            for (var i = 0; i < kinds.Count; i++)
            {
                var kind = kinds[i];
                var icon = CapabilityIconFactory.Create(GetIconType(kind));
                if (icon == null)
                    continue;

                icon.Width = AreaWidth;
                icon.Height = iconHeight;
                icon.HorizontalAlignment = HorizontalAlignment.Center;
                icon.VerticalAlignment = VerticalAlignment.Center;
                icon.ToolTip = BuildToolTip(kind, result);
                ToolTipService.SetInitialShowDelay(icon, 300);

                // i = 0 is the lowest number. Rows are numbered top-to-bottom,
                // so the bottom row is rowCount - 1.
                Grid.SetRow(icon, rowCount - 1 - i);
                Children.Add(icon);
            }
        }

        static object BuildToolTip(ShipCapabilityKind kind, ShipCapabilityResult result)
        {
            switch (kind)
            {
                case ShipCapabilityKind.OpeningAsw:
                    return "先制对潜";
                case ShipCapabilityKind.AntiAirCutIn:
                    if (result.AntiAirCutInIds != null && result.AntiAirCutInIds.Count > 0)
                        return CapabilityTableFactory.BuildSingleShipAntiAirCutInTable(result.AntiAirCutInIds);
                    return "对空CI";
                case ShipCapabilityKind.RocketBarrage:
                    return string.Format(
                        CultureInfo.InvariantCulture,
                        "对空喷进弹幕（发动率 {0:0.0}%）",
                        result.RocketBarrageRate);
                default:
                    return string.Empty;
            }
        }
    }
}
