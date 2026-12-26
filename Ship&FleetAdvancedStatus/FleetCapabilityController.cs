using Sakuno.KanColle.Amatsukaze.Game.Models;
using Sakuno.KanColle.Amatsukaze.Views.Game;
using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Threading;

namespace Sakuno.KanColle.Amatsukaze.Plugin.ShipAndFleetAdvancedStatus
{
    /// <summary>
    /// Finds the FleetDetail row grids, inserts a fixed 2:1 capacity area
    /// between the name and level columns, and refreshes the icons.
    /// </summary>
    internal sealed class FleetCapabilityController
    {
        const int TimerIntervalMilliseconds = 500;
        const string FleetDetailTypeName = "Sakuno.KanColle.Amatsukaze.Views.Game.FleetDetail";
        const string ShipNameSharedSizeGroup = "ShipName";
        const string ShipLevelSharedSizeGroup = "ShipLevel";
        const string RangeColumnSharedSizeGroup = "ShipAndFleetAdvancedStatusRange";
        const double OriginalConditionColumnWidth = 30;
        internal const string RangeModuleTag = "ShipAndFleetAdvancedStatusRange";

        static readonly object InstanceLock = new object();
        static FleetCapabilityController s_Instance;

        readonly object _stateLock = new object();
        bool _initialized;
        bool _loggedInjection;
        Dispatcher _dispatcher;
        DispatcherTimer _timer;

        internal static FleetCapabilityController Instance
        {
            get
            {
                lock (InstanceLock)
                {
                    if (s_Instance == null)
                        s_Instance = new FleetCapabilityController();
                    return s_Instance;
                }
            }
        }

        internal void Initialize()
        {
            lock (_stateLock)
            {
                if (_initialized)
                    return;
                _initialized = true;
            }

            _dispatcher = Application.Current != null
                ? Application.Current.Dispatcher
                : Dispatcher.CurrentDispatcher;

            // FleetDetail generates new Grids every time the fleet tab changes.
            // The normal timer scan is too slow for those rows (the reserved
            // area would be missing for up to 500 ms). Registering a Loaded
            // class handler lets us insert the column as soon as the new row is
            // loaded, before it is painted.
            EventManager.RegisterClassHandler(
                typeof(Grid),
                FrameworkElement.LoadedEvent,
                new RoutedEventHandler(OnGridLoaded),
                true);

            // Inject the new header modules before their first render when the
            // total-status presenter is loaded (including when FleetDetail is
            // recreated after a fleet switch).
            EventManager.RegisterClassHandler(
                typeof(FleetTotalStatusPresenter),
                FrameworkElement.LoadedEvent,
                new RoutedEventHandler(OnFleetTotalStatusPresenterLoaded),
                true);

            _timer = new DispatcherTimer(DispatcherPriority.Background, _dispatcher)
            {
                Interval = TimeSpan.FromMilliseconds(TimerIntervalMilliseconds),
            };
            _timer.Tick += OnTimerTick;
            _timer.Start();

            ShipAndFleetAdvancedStatusLog.Write(
                "Fleet capability controller initialized. Ship master revision: " +
                ShipMasterData.DataRevision + "; entries: " + ShipMasterData.Count);
        }

        void OnGridLoaded(object sender, RoutedEventArgs e)
        {
            var grid = sender as Grid;
            if (grid == null || !IsFleetShipRow(grid))
                return;

            try
            {
                ShipCapabilityArea area;
                if (!TryGetDirectArea(grid, out area))
                {
                    if (InjectRow(grid, out area))
                        LogFirstInjection(grid);
                }

                EnsureRangeModule(grid);
                ApplyCapabilityAreaVisibility(grid, area);
            }
            catch (Exception exception)
            {
                ShipAndFleetAdvancedStatusLog.WriteOnce(
                    "grid-loaded-error",
                    "Immediate capability row injection failed: " + exception);
            }
        }

        void OnFleetTotalStatusPresenterLoaded(object sender, RoutedEventArgs e)
        {
            var presenter = sender as FleetTotalStatusPresenter;
            if (presenter == null)
                return;

            try
            {
                FleetInfoInjector.ProcessPresenter(presenter);
            }
            catch (Exception exception)
            {
                ShipAndFleetAdvancedStatusLog.WriteOnce(
                    "fleet-info-loaded-error",
                    "Fleet info injection on presenter load failed: " + exception);
            }
        }

        void OnTimerTick(object sender, EventArgs e)
        {
            if (_dispatcher == null || _dispatcher.HasShutdownStarted || _dispatcher.HasShutdownFinished)
                return;

            try
            {
                ApplyNow();
            }
            catch (Exception exception)
            {
                ShipAndFleetAdvancedStatusLog.WriteOnce("scan-error", "Fleet capability scan failed: " + exception);
            }
        }

        void ApplyNow()
        {
            var application = Application.Current;
            if (application == null)
                return;

            foreach (Window window in application.Windows)
            {
                if (window == null)
                    continue;

                var fleetDetails = new List<DependencyObject>();
                FindElementsOfType(window, FleetDetailTypeName, fleetDetails);
                foreach (var fleetDetail in fleetDetails)
                    ProcessFleetDetail(fleetDetail);
            }
        }

        void ProcessFleetDetail(DependencyObject fleetDetail)
        {
            var grids = new List<Grid>();
            FindDescendantGrids(fleetDetail, grids);

            foreach (var grid in grids)
            {
                if (grid == null || !IsFleetShipRow(grid))
                    continue;

                ShipCapabilityArea area;
                if (TryGetDirectArea(grid, out area))
                    area.Refresh();
                else if (InjectRow(grid, out area))
                    LogFirstInjection(grid);

                EnsureRangeModule(grid);
                ApplyCapabilityAreaVisibility(grid, area);
            }

            FleetInfoInjector.Process(fleetDetail);
        }

        internal void RefreshNow()
        {
            try
            {
                var dispatcher = _dispatcher;
                if (dispatcher != null && !dispatcher.CheckAccess())
                {
                    dispatcher.BeginInvoke(new Action(ApplyNow));
                    return;
                }

                ApplyNow();
            }
            catch (Exception exception)
            {
                ShipAndFleetAdvancedStatusLog.WriteOnce("refresh-now-error", "Display refresh failed: " + exception);
            }
        }

        void LogFirstInjection(Grid grid)
        {
            if (_loggedInjection)
                return;

            _loggedInjection = true;

            var ship = grid != null ? grid.DataContext as Ship : null;
            ShipAndFleetAdvancedStatusLog.WriteOnce(
                "first-injection",
                "Injected capability area into FleetDetail; first row ship ID " +
                (ship != null && ship.Info != null ? ship.Info.ID.ToString() : "?"));
        }

        static void FindElementsOfType(
            DependencyObject node,
            string typeName,
            List<DependencyObject> results)
        {
            if (node == null)
                return;

            var element = node as FrameworkElement;
            if (element != null && element.GetType().FullName == typeName)
            {
                results.Add(node);
                return;
            }

            var count = VisualTreeHelper.GetChildrenCount(node);
            for (var i = 0; i < count; i++)
                FindElementsOfType(VisualTreeHelper.GetChild(node, i), typeName, results);
        }

        static void FindDescendantGrids(DependencyObject node, List<Grid> results)
        {
            if (node == null)
                return;

            var grid = node as Grid;
            if (grid != null)
                results.Add(grid);

            var count = VisualTreeHelper.GetChildrenCount(node);
            for (var i = 0; i < count; i++)
                FindDescendantGrids(VisualTreeHelper.GetChild(node, i), results);
        }

        static bool TryGetDirectArea(Grid grid, out ShipCapabilityArea area)
        {
            foreach (UIElement child in grid.Children)
            {
                area = child as ShipCapabilityArea;
                if (area != null)
                    return true;
            }

            area = null;
            return false;
        }

        static bool IsFleetShipRow(Grid grid)
        {
            // These SharedSizeGroup names are unique to the FleetDetail row
            // template. Do not depend on DataContext here: the row Grid can be
            // loaded before its Ship DataContext is assigned, and the reserved
            // area must already be present by then.
            if (grid.ColumnDefinitions.Count < 2)
                return false;

            var hasName = false;
            var hasLevel = false;
            foreach (var column in grid.ColumnDefinitions)
            {
                if (column.SharedSizeGroup == ShipNameSharedSizeGroup)
                    hasName = true;
                else if (column.SharedSizeGroup == ShipLevelSharedSizeGroup)
                    hasLevel = true;
            }

            return hasName && hasLevel;
        }

        internal static void EnsureRangeModule(Grid grid)
        {
            if (grid == null)
                return;

            var existingRange = FindRangeTextBlock(grid);
            if (existingRange != null)
            {
                UpdateRangeModule(grid, existingRange);
                return;
            }

            var condition = FindConditionTextBlock(grid);
            if (condition == null)
                return;

            var conditionColumn = Grid.GetColumn(condition);
            if (conditionColumn < 0 || conditionColumn >= grid.ColumnDefinitions.Count)
                return;

            var conditionDefinition = grid.ColumnDefinitions[conditionColumn];

            // Keep the native 30 DIP Condition column unchanged so its visual
            // spacing stays exactly like ING. The range cell starts at the same
            // size (27 DIP content width plus the 3 DIP left margin) and only
            // grows when a longer value such as "超長+" needs more room.
            // Sharing the range column keeps every row's fuel column aligned.
            conditionDefinition.Width = new GridLength(OriginalConditionColumnWidth);
            conditionDefinition.SharedSizeGroup = null;

            grid.ColumnDefinitions.Insert(conditionColumn + 1, new ColumnDefinition
            {
                Width = GridLength.Auto,
                SharedSizeGroup = RangeColumnSharedSizeGroup,
            });

            foreach (UIElement existing in grid.Children)
            {
                var column = Grid.GetColumn(existing);
                if (column > conditionColumn)
                    Grid.SetColumn(existing, column + 1);
            }

            var rangeColumn = conditionColumn + 1;

            // ING's FleetDetail template shrinks the Condition text to 13 DIP
            // when cond is 100. Do not derive the range font from
            // condition.FontSize, or rows whose cond is 100 would get 12 DIP
            // while all other rows get 13 DIP. Use the row's inherited base
            // font (14 DIP in ING) so every range label has the same size.
            var baseFontSize = TextElement.GetFontSize(grid);
            if (double.IsNaN(baseFontSize) || baseFontSize <= 0)
                baseFontSize = 14.0;

            var range = new TextBlock
            {
                Margin = condition.Margin,
                TextAlignment = TextAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                // Match the original Condition cell's content width; Auto's
                // desired width extends this only when the text requires it.
                MinWidth = Math.Max(0, OriginalConditionColumnWidth - condition.Margin.Left - condition.Margin.Right),
                // The range text is one DIP smaller than the row's base text.
                FontSize = Math.Max(1.0, baseFontSize - 1.0),
                Tag = RangeModuleTag,
            };
            Grid.SetColumn(range, rangeColumn);
            Grid.SetRow(range, Grid.GetRow(condition));
            Grid.SetRowSpan(range, Grid.GetRowSpan(condition));

            range.DataContextChanged += OnRangeDataContextChanged;
            range.Loaded += OnRangeLoaded;
            grid.Children.Add(range);
            UpdateRangeModule(grid, range);
        }

        static void UpdateRangeModule(Grid grid, TextBlock range)
        {
            if (grid == null || range == null)
                return;

            var showRange = ShipAndFleetAdvancedStatusSettings.Instance.IsEnabled(ShipCapabilityDisplayItem.Range);
            var condition = FindConditionTextBlock(grid);
            if (condition != null)
            {
                var conditionColumn = Grid.GetColumn(condition);
                if (conditionColumn >= 0 && conditionColumn < grid.ColumnDefinitions.Count)
                {
                    grid.ColumnDefinitions[conditionColumn].Width =
                        new GridLength(OriginalConditionColumnWidth);
                }
            }

            var rangeColumn = Grid.GetColumn(range);
            if (rangeColumn >= 0 && rangeColumn < grid.ColumnDefinitions.Count)
            {
                var rangeDefinition = grid.ColumnDefinitions[rangeColumn];
                rangeDefinition.Width = showRange ? GridLength.Auto : new GridLength(0);
                rangeDefinition.SharedSizeGroup = showRange ? RangeColumnSharedSizeGroup : null;
            }

            range.Visibility = showRange ? Visibility.Visible : Visibility.Collapsed;
            if (showRange)
                UpdateRangeText(range);
        }

        internal static void ApplyCapabilityAreaVisibility(Grid grid, ShipCapabilityArea area)
        {
            if (grid == null || area == null)
                return;

            var settings = ShipAndFleetAdvancedStatusSettings.Instance;
            var show = settings.IsEnabled(ShipCapabilityDisplayItem.OpeningAsw) ||
                       settings.IsEnabled(ShipCapabilityDisplayItem.AntiAirCutIn) ||
                       settings.IsEnabled(ShipCapabilityDisplayItem.RocketBarrage);

            area.Visibility = show ? Visibility.Visible : Visibility.Collapsed;
            var column = Grid.GetColumn(area);
            if (column >= 0 && column < grid.ColumnDefinitions.Count)
            {
                grid.ColumnDefinitions[column].Width = new GridLength(
                    show ? ShipCapabilityArea.AreaWidth + 2 * ShipCapabilityArea.HorizontalSpacing : 0);
            }
        }

        static TextBlock FindRangeTextBlock(Grid grid)
        {
            foreach (UIElement child in grid.Children)
            {
                var text = child as TextBlock;
                if (text != null && object.Equals(text.Tag, RangeModuleTag))
                    return text;
            }
            return null;
        }

        static void OnRangeDataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
        {
            UpdateRangeText(sender as TextBlock);
        }

        static void OnRangeLoaded(object sender, RoutedEventArgs e)
        {
            UpdateRangeText(sender as TextBlock);
        }

        static void UpdateRangeText(TextBlock range)
        {
            if (range == null)
                return;

            try
            {
                var ship = range.DataContext as Ship;
                var model = ShipCapabilityAdapter.Create(ship);
                var displayRange = ShipRangeCalculator.Calculate(model);
                var text = ShipRangeTextConverter.Format(displayRange);
                if (!string.Equals(range.Text, text, StringComparison.Ordinal))
                    range.Text = text;
            }
            catch (Exception exception)
            {
                ShipAndFleetAdvancedStatusLog.WriteOnce(
                    "range-update-error",
                    "Fleet row range update failed: " + exception);
            }
        }

        static TextBlock FindConditionTextBlock(Grid grid)
        {
            foreach (UIElement child in grid.Children)
            {
                var text = child as TextBlock;
                if (text == null)
                    continue;

                if (text.Name == "Condition")
                    return text;

                var binding = BindingOperations.GetBinding(text, TextBlock.TextProperty);
                if (binding != null && binding.Path != null && binding.Path.Path == "Condition")
                    return text;
            }

            return null;
        }

        internal static bool InjectRow(Grid grid, out ShipCapabilityArea area)
        {
            area = null;

            if (grid == null)
                return false;

            ShipCapabilityArea existing;
            if (TryGetDirectArea(grid, out existing))
            {
                area = existing;
                return false;
            }

            // Insert between the existing ShipName (column 0) and ShipLevel
            // (original column 1).
            grid.ColumnDefinitions.Insert(1, new ColumnDefinition
            {
                Width = new GridLength(
                    ShipCapabilityArea.AreaWidth + 2 * ShipCapabilityArea.HorizontalSpacing),
            });

            foreach (UIElement child in grid.Children)
            {
                var column = Grid.GetColumn(child);
                if (column >= 1)
                    Grid.SetColumn(child, column + 1);
            }

            area = new ShipCapabilityArea();
            Grid.SetColumn(area, 1);
            Grid.SetRow(area, 0);
            Grid.SetRowSpan(area, 2);
            grid.Children.Add(area);
            area.Refresh();
            ApplyCapabilityAreaVisibility(grid, area);
            return true;
        }
    }
}
