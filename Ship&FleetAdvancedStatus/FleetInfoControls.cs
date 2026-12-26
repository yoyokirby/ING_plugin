using Sakuno.KanColle.Amatsukaze.Game.Models;
using Sakuno.UserInterface.Controls;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;

namespace Sakuno.KanColle.Amatsukaze.Plugin.ShipAndFleetAdvancedStatus
{
    internal interface IFleetInfoRefreshable
    {
        void Refresh();
    }

    /// <summary>
    /// Shared clickable top-row module. It uses the native flat drop-down
    /// style and a label/value header so it matches the existing LoS,
    /// fighter-power, and total-status controls.
    /// </summary>
    internal abstract class FleetInfoDropDownControl : DropDownButton, IFleetInfoRefreshable
    {
        readonly StackPanel _headerPanel;
        readonly TextBlock _valueText;

        protected FleetInfoDropDownControl(string label)
        {
            Margin = new Thickness(8, 0, 0, 0);
            VerticalAlignment = VerticalAlignment.Center;
            PopupAutoClose = false;
            ShowDropDownMarker = true;
            SetResourceReference(StyleProperty, "FlatDropDownButtonStyle");
            // Native LoS/FighterPower/total-status menus use this foreground.
            // Explicitly setting it avoids the popup content falling back to
            // black when the controls are created before the theme has been
            // applied on the first startup.
            SetResourceReference(ForegroundProperty, "ActiveForegroundBrushKey");

            _headerPanel = new StackPanel { Orientation = Orientation.Horizontal };
            _headerPanel.Children.Add(new TextBlock { Text = label });
            _valueText = new TextBlock { Margin = new Thickness(4, 0, 0, 0) };
            _headerPanel.Children.Add(_valueText);
            Header = _headerPanel;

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

        public void Refresh()
        {
            try
            {
                if (!IsFeatureEnabled(ShipAndFleetAdvancedStatusSettings.Instance))
                {
                    Visibility = Visibility.Collapsed;
                    return;
                }

                RefreshCore();
                ApplyFontSizes();
            }
            catch (Exception exception)
            {
                ShipAndFleetAdvancedStatusLog.WriteOnce(
                    "fleet-info-" + GetType().Name,
                    "Fleet info control refresh failed (" + GetType().Name + "): " + exception);
            }
        }

        protected virtual bool IsFeatureEnabled(ShipAndFleetAdvancedStatusSettings settings)
        {
            return true;
        }

        protected abstract void RefreshCore();

        protected Fleet GetFleet()
        {
            return DataContext as Fleet;
        }

        protected void SetValue(string value)
        {
            _valueText.Text = value;
        }

        protected void SetMenuContent(UIElement content)
        {
            Content = content;
            ApplyFontSizes();
        }

        protected static Border MakeMenuSurface(UIElement content)
        {
            var border = content as Border;
            if (border == null)
                border = new Border { Child = content };

            border.Padding = new Thickness(0);
            border.SetResourceReference(Border.BackgroundProperty, "BackgroundBrushKey");
            border.SetResourceReference(TextElement.ForegroundProperty, "ActiveForegroundBrushKey");
            return border;
        }

        void ApplyFontSizes()
        {
            TextElement.SetFontSize(_headerPanel, FontSize);
            var content = Content as DependencyObject;
            if (content != null)
                TextElement.SetFontSize(content, FontSize);
        }
    }

    internal sealed class FleetNightContactRateControl : FleetInfoDropDownControl
    {
        string _lastKey;

        internal FleetNightContactRateControl()
            : base("夜侦:")
        {
        }

        protected override bool IsFeatureEnabled(ShipAndFleetAdvancedStatusSettings settings)
        {
            return settings.IsEnabled(ShipCapabilityDisplayItem.NightContactRate);
        }

        protected override void RefreshCore()
        {
            var ships = ShipCapabilityAdapter.CreateFleetShips(GetFleet());
            var result = FleetInfoCalculator.CalculateNightContactRate(ships);

            if (!result.HasNightScout)
            {
                Visibility = Visibility.Collapsed;
                _lastKey = null;
                SetValue(string.Empty);
                SetMenuContent(null);
                return;
            }

            Visibility = Visibility.Visible;
            SetValue(CapabilityTableFactory.FormatRate(result.RatePercent));

            var key = BuildKey(result);
            if (key == _lastKey)
                return;

            _lastKey = key;
            SetMenuContent(MakeMenuSurface(CapabilityTableFactory.BuildNightScoutTable(result)));
        }

        static string BuildKey(FleetNightContactResult result)
        {
            var builder = new StringBuilder();
            builder.Append(result.RatePercent.ToString("0.000", CultureInfo.InvariantCulture));
            if (result.ShipRates != null)
            {
                foreach (var row in result.ShipRates)
                {
                    builder.Append('|');
                    builder.Append(row.ShipID);
                    builder.Append(':');
                    builder.Append(row.RatePercent.ToString("0.000", CultureInfo.InvariantCulture));
                }
            }
            return builder.ToString();
        }
    }

    internal sealed class FleetAntiAirCutInRateControl : FleetInfoDropDownControl
    {
        string _lastKey;

        internal FleetAntiAirCutInRateControl()
            : base("对空CI:")
        {
        }

        protected override bool IsFeatureEnabled(ShipAndFleetAdvancedStatusSettings settings)
        {
            return settings.IsEnabled(ShipCapabilityDisplayItem.FleetAntiAirCutIn);
        }

        protected override void RefreshCore()
        {
            var ships = ShipCapabilityAdapter.CreateFleetShips(GetFleet());
            var result = FleetInfoCalculator.CalculateAntiAirCutIn(ships);

            if (!result.HasAntiAirCutIn)
            {
                Visibility = Visibility.Collapsed;
                _lastKey = null;
                SetValue(string.Empty);
                SetMenuContent(null);
                return;
            }

            Visibility = Visibility.Visible;
            SetValue(CapabilityTableFactory.FormatRate(result.TotalRatePercent));

            var key = BuildKey(result);
            if (key == _lastKey)
                return;

            _lastKey = key;
            SetMenuContent(MakeMenuSurface(CapabilityTableFactory.BuildFleetAntiAirCutInTable(result)));
        }

        static string BuildKey(FleetAntiAirCutInResult result)
        {
            var builder = new StringBuilder();
            builder.Append(result.TotalRatePercent.ToString("0.000", CultureInfo.InvariantCulture));
            if (result.Rows != null)
            {
                foreach (var row in result.Rows)
                {
                    builder.Append('|');
                    builder.Append(row.ShipID);
                    builder.Append(':');
                    builder.Append(row.CutInID);
                    builder.Append(':');
                    builder.Append(row.RatePercent.ToString("0.000", CultureInfo.InvariantCulture));
                }
            }
            return builder.ToString();
        }
    }

    internal sealed class FleetSmokeRateControl : FleetInfoDropDownControl
    {
        string _lastKey;

        internal FleetSmokeRateControl()
            : base("烟幕:")
        {
        }

        protected override bool IsFeatureEnabled(ShipAndFleetAdvancedStatusSettings settings)
        {
            return settings.IsEnabled(ShipCapabilityDisplayItem.Smoke);
        }

        protected override void RefreshCore()
        {
            var ships = ShipCapabilityAdapter.CreateFleetShips(GetFleet());
            var result = FleetInfoCalculator.CalculateSmoke(ships);

            if (!result.HasSmoke)
            {
                Visibility = Visibility.Collapsed;
                _lastKey = null;
                SetValue(string.Empty);
                SetMenuContent(null);
                return;
            }

            Visibility = Visibility.Visible;
            SetValue(CapabilityTableFactory.FormatRate(result.TotalRatePercent));

            var key = BuildKey(result);
            if (key == _lastKey)
                return;

            _lastKey = key;
            SetMenuContent(MakeMenuSurface(CapabilityTableFactory.BuildSmokeTable(result)));
        }

        static string BuildKey(FleetSmokeResult result)
        {
            var builder = new StringBuilder();
            for (var i = 0; i < result.LayerRatePercents.Length; i++)
            {
                if (i > 0)
                    builder.Append('|');
                builder.Append(result.LayerRatePercents[i].ToString("0.000", CultureInfo.InvariantCulture));
            }
            return builder.ToString();
        }
    }

    /// <summary>
    /// Two TP rows in the total-status drop-down, laid out like the native
    /// ListBoxItem rows (6,4 padding, label left, value right, hover tint).
    /// </summary>
    internal sealed class FleetTpPanel : StackPanel, IFleetInfoRefreshable
    {
        readonly TextBlock _tpText;
        readonly TextBlock _tp2Text;
        readonly Border _tpRow;
        readonly Border _tpVehicleRow;

        internal FleetTpPanel()
        {
            Orientation = Orientation.Vertical;
            DataContextChanged += OnDataContextChanged;
            Loaded += OnLoaded;

            _tpRow = CreateRow("TP", out _tpText);
            _tpVehicleRow = CreateRow("TP(战车)", out _tp2Text);
            Children.Add(_tpRow);
            Children.Add(_tpVehicleRow);
        }

        void OnDataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
        {
            Refresh();
        }

        void OnLoaded(object sender, RoutedEventArgs e)
        {
            Refresh();
        }

        public void Refresh()
        {
            try
            {
                var settings = ShipAndFleetAdvancedStatusSettings.Instance;
                var showTp = settings.IsEnabled(ShipCapabilityDisplayItem.TransportPower);
                var showTpVehicle = settings.IsEnabled(ShipCapabilityDisplayItem.TransportPowerVehicle);
                _tpRow.Visibility = showTp ? Visibility.Visible : Visibility.Collapsed;
                _tpVehicleRow.Visibility = showTpVehicle ? Visibility.Visible : Visibility.Collapsed;
                Visibility = showTp || showTpVehicle ? Visibility.Visible : Visibility.Collapsed;
                if (!showTp && !showTpVehicle)
                    return;

                var fleet = DataContext as Fleet;
                var result = FleetInfoCalculator.CalculateTransportPower(
                    ShipCapabilityAdapter.CreateFleetShips(fleet));

                _tpText.Text = string.Format(
                    CultureInfo.InvariantCulture,
                    "S {0:0} / A {1}",
                    result.Tp,
                    result.TpA);
                _tp2Text.Text = string.Format(
                    CultureInfo.InvariantCulture,
                    "S {0} / A {1}",
                    result.Tp2,
                    result.Tp2A);
            }
            catch (Exception exception)
            {
                ShipAndFleetAdvancedStatusLog.WriteOnce(
                    "fleet-tp-refresh",
                    "Fleet transport power refresh failed: " + exception);
            }
        }

        static Border CreateRow(string label, out TextBlock valueText)
        {
            var grid = new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition());
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(8) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var labelText = new TextBlock { Text = label };
            valueText = new TextBlock
            {
                HorizontalAlignment = HorizontalAlignment.Right,
                TextAlignment = TextAlignment.Right,
            };

            Grid.SetColumn(labelText, 0);
            Grid.SetColumn(valueText, 2);
            grid.Children.Add(labelText);
            grid.Children.Add(valueText);

            var row = new Border
            {
                Padding = new Thickness(6, 4, 6, 4),
                Background = Brushes.Transparent,
                Child = grid,
            };
            row.MouseEnter += delegate
            {
                row.Background = row.TryFindResource("ActiveBackgroundBrushKey") as Brush ?? Brushes.Transparent;
            };
            row.MouseLeave += delegate
            {
                row.Background = Brushes.Transparent;
            };
            return row;
        }
    }

    /// <summary>
    /// Clickable contact-rate module with a table-style menu. State rows use
    /// the same native menu hover/selected background as LoS/FighterPower.
    /// </summary>
    internal sealed class FleetContactRateControl : FleetInfoDropDownControl
    {
        readonly Border _popupRoot;
        readonly Border[] _stateRowBackgrounds;
        readonly TextBlock[] _startTexts;
        readonly TextBlock[] _contact120Texts;
        readonly TextBlock[] _contact117Texts;
        readonly TextBlock[] _contact112Texts;
        readonly TextBlock[] _totalTexts;
        int _selectedAirState;
        IList<FleetContactRate> _rates;

        internal FleetContactRateControl()
            : base("触接:")
        {
            _stateRowBackgrounds = new Border[3];
            _startTexts = new TextBlock[3];
            _contact120Texts = new TextBlock[3];
            _contact117Texts = new TextBlock[3];
            _contact112Texts = new TextBlock[3];
            _totalTexts = new TextBlock[3];

            _popupRoot = BuildPopupContent();
            Content = _popupRoot;
        }

        protected override bool IsFeatureEnabled(ShipAndFleetAdvancedStatusSettings settings)
        {
            return settings.IsEnabled(ShipCapabilityDisplayItem.ContactRate);
        }

        protected override void RefreshCore()
        {
            Visibility = Visibility.Visible;
            var ships = ShipCapabilityAdapter.CreateFleetShips(DataContext as Fleet);
            _rates = FleetInfoCalculator.CalculateContactRates(ships);

            for (var i = 0; i < 3; i++)
            {
                var rate = _rates[i];
                _startTexts[i].Text = CapabilityTableFactory.FormatRate(rate.StartRatePercent);
                _contact120Texts[i].Text = CapabilityTableFactory.FormatRate(rate.Contact120Percent);
                _contact117Texts[i].Text = CapabilityTableFactory.FormatRate(rate.Contact117Percent);
                _contact112Texts[i].Text = CapabilityTableFactory.FormatRate(rate.Contact112Percent);
                _totalTexts[i].Text = CapabilityTableFactory.FormatRate(rate.TotalRatePercent);
            }

            UpdateRowVisuals();
            UpdateHeader();
        }

        void UpdateHeader()
        {
            if (_rates == null || _selectedAirState < 0 || _selectedAirState >= _rates.Count)
            {
                SetValue("--");
                return;
            }

            SetValue(CapabilityTableFactory.FormatRate(
                _rates[_selectedAirState].TotalRatePercent));
        }

        Border BuildPopupContent()
        {
            var grid = new Grid();
            for (var i = 0; i < 6; i++)
                grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            for (var i = 0; i < 4; i++)
                grid.RowDefinitions.Add(new RowDefinition());

            // Row backgrounds are behind the table cells and receive mouse
            // input, giving the same hover/selected-row visual as the native
            // LoS/FighterPower/TotalStatus menus.
            var stateLabels = new[] { "确保", "优势", "劣势" };
            for (var state = 0; state < 3; state++)
            {
                var row = state + 1;
                var stateIndex = state;
                var background = new Border { Background = Brushes.Transparent };
                Grid.SetRow(background, row);
                Grid.SetColumn(background, 0);
                Grid.SetColumnSpan(background, 6);
                background.MouseLeftButtonUp += delegate
                {
                    if (_selectedAirState == stateIndex)
                        return;

                    _selectedAirState = stateIndex;
                    UpdateRowVisuals();
                    UpdateHeader();
                };
                background.MouseEnter += delegate
                {
                    if (_selectedAirState == stateIndex)
                        return;
                    background.Background = TryFindBrush("ActiveBackgroundBrushKey");
                };
                background.MouseLeave += delegate
                {
                    background.Background = _selectedAirState == stateIndex
                        ? TryFindBrush("AccentBrushKey")
                        : Brushes.Transparent;
                };
                grid.Children.Add(background);
                _stateRowBackgrounds[state] = background;
            }

            AddHeaderCell(grid, 0, 0, "制空状态", false);
            AddHeaderCell(grid, 0, 1, "开始率", true);
            AddHeaderCell(grid, 0, 2, "×1.2", true);
            AddHeaderCell(grid, 0, 3, "×1.17", true);
            AddHeaderCell(grid, 0, 4, "×1.12", true);
            AddHeaderCell(grid, 0, 5, "合计", true);

            for (var state = 0; state < 3; state++)
            {
                var row = state + 1;

                AddStateCell(grid, row, stateLabels[state]);
                _startTexts[state] = AddValueCell(grid, row, 1);
                _contact120Texts[state] = AddValueCell(grid, row, 2);
                _contact117Texts[state] = AddValueCell(grid, row, 3);
                _contact112Texts[state] = AddValueCell(grid, row, 4);
                _totalTexts[state] = AddValueCell(grid, row, 5);
            }

            var border = new Border
            {
                Padding = new Thickness(0),
                Child = grid,
            };
            border.SetResourceReference(Border.BackgroundProperty, "BackgroundBrushKey");
            border.SetResourceReference(TextElement.ForegroundProperty, "ActiveForegroundBrushKey");
            return border;
        }

        void UpdateRowVisuals()
        {
            for (var i = 0; i < _stateRowBackgrounds.Length; i++)
            {
                _stateRowBackgrounds[i].Background = i == _selectedAirState
                    ? TryFindBrush("AccentBrushKey")
                    : Brushes.Transparent;
            }
        }

        Brush TryFindBrush(string key)
        {
            var brush = TryFindResource(key) as Brush;
            return brush ?? Brushes.Transparent;
        }

        static void AddStateCell(Grid grid, int row, string text)
        {
            var cell = new TextBlock
            {
                Text = text,
                Margin = new Thickness(6, 4, 6, 4),
                VerticalAlignment = VerticalAlignment.Center,
                IsHitTestVisible = false,
            };
            Grid.SetRow(cell, row);
            Grid.SetColumn(cell, 0);
            grid.Children.Add(cell);
        }

        static TextBlock AddValueCell(Grid grid, int row, int column)
        {
            var text = new TextBlock
            {
                Margin = new Thickness(6, 4, 6, 4),
                VerticalAlignment = VerticalAlignment.Center,
                HorizontalAlignment = HorizontalAlignment.Right,
                TextAlignment = TextAlignment.Right,
                IsHitTestVisible = false,
            };
            Grid.SetRow(text, row);
            Grid.SetColumn(text, column);
            grid.Children.Add(text);
            return text;
        }

        static void AddHeaderCell(Grid grid, int row, int column, string text, bool rightAligned)
        {
            var cell = new TextBlock
            {
                Text = text,
                Margin = new Thickness(6, 4, 6, 4),
                VerticalAlignment = VerticalAlignment.Center,
                HorizontalAlignment = rightAligned ? HorizontalAlignment.Right : HorizontalAlignment.Left,
                TextAlignment = rightAligned ? TextAlignment.Right : TextAlignment.Left,
                FontWeight = FontWeights.SemiBold,
            };
            Grid.SetRow(cell, row);
            Grid.SetColumn(cell, column);
            grid.Children.Add(cell);
        }
    }
}
