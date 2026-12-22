using Sakuno.KanColle.Amatsukaze;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Reflection;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
using System.Windows.Threading;

namespace Sakuno.KanColle.Amatsukaze.Plugin.TabLayout
{
    internal enum SortieTabLayoutMode
    {
        Horizontal,
        Vertical,
    }

    /// <summary>
    /// ING's internal CurrentDock orientation names are reversed compared with
    /// the layout names used by this plugin:
    ///
    ///   information above/below the game ("横版布局") -> game dock is Top/Bottom
    ///   -> DockToOrientationConverter returns Vertical -> Battle's "Vertical"
    ///   style branch.
    ///
    ///   information left/right of the game ("竖版布局") -> game dock is Left/Right
    ///   -> DockToOrientationConverter returns Horizontal -> Battle's "Horizontal"
    ///   style branch (and Information's default template, which has no
    ///   Horizontal trigger).
    ///
    /// This controller forces one of the two ING layouts on the Battle /
    /// Battle.Information views inside the Sortie tab, without changing the
    /// global ING layout or any other tab.
    /// </summary>
    internal sealed class SortieTabLayoutController
    {
        const int TimerIntervalMilliseconds = 100;
        const string ModeDataStoreKey = "tablayout.sortie.layout";
        const string LegacyModeDataStoreKey = "sortietablayout.mode";
        const string SortieOverviewTypeName = "Sakuno.KanColle.Amatsukaze.Views.Game.SortieOverview";
        const string BattleTypeName = "Sakuno.KanColle.Amatsukaze.Views.Game.Events.Battle";
        const string BattleInformationTypeName = "Sakuno.KanColle.Amatsukaze.Views.Game.Battle.Information";

        static readonly object InstanceLock = new object();
        static SortieTabLayoutController s_Instance;

        readonly object _modeLock = new object();
        SortieTabLayoutMode _mode = SortieTabLayoutMode.Vertical;
        bool _initialized;
        Dispatcher _dispatcher;
        DispatcherTimer _timer;

        internal static SortieTabLayoutController Instance
        {
            get
            {
                lock (InstanceLock)
                {
                    if (s_Instance == null)
                        s_Instance = new SortieTabLayoutController();

                    return s_Instance;
                }
            }
        }

        internal SortieTabLayoutMode Mode
        {
            get
            {
                lock (_modeLock)
                    return _mode;
            }
        }

        internal void Initialize()
        {
            if (_initialized)
                return;

            _initialized = true;
            _dispatcher = Application.Current != null
                ? Application.Current.Dispatcher
                : Dispatcher.CurrentDispatcher;

            lock (_modeLock)
                _mode = LoadMode();

            _timer = new DispatcherTimer(DispatcherPriority.Background, _dispatcher)
            {
                Interval = TimeSpan.FromMilliseconds(TimerIntervalMilliseconds),
            };
            _timer.Tick += OnTimerTick;
            _timer.Start();

            ApplyNow();
        }

        internal void SetMode(SortieTabLayoutMode mode)
        {
            var changed = false;

            lock (_modeLock)
            {
                if (_mode != mode)
                {
                    _mode = mode;
                    changed = true;
                }
            }

            if (!changed)
                return;

            SaveMode(mode);

            var dispatcher = _dispatcher;
            if (dispatcher == null || dispatcher.HasShutdownStarted || dispatcher.HasShutdownFinished)
                return;

            try
            {
                if (dispatcher.CheckAccess())
                    ApplyModeOnUiThread();
                else
                    dispatcher.BeginInvoke(DispatcherPriority.Background, new Action(ApplyModeOnUiThread));
            }
            catch (Exception exception)
            {
                Trace.WriteLine("[SortieTabLayout] Scheduling apply failed: " + exception.Message);
            }
        }

        void ApplyModeOnUiThread()
        {
            if (!_initialized || _timer == null)
                return;

            ApplyNow();
        }

        void OnTimerTick(object sender, EventArgs e)
        {
            if (_dispatcher == null || _dispatcher.HasShutdownStarted || _dispatcher.HasShutdownFinished)
                return;

            ApplyNow();
        }

        void ApplyNow()
        {
            try
            {
                ApplyNowCore();
            }
            catch (Exception exception)
            {
                Trace.WriteLine("[SortieTabLayout] Layout update failed: " + exception.Message);
            }
        }

        void ApplyNowCore()
        {
            var application = Application.Current;
            if (application == null)
                return;

            var mode = Mode;

            foreach (Window window in application.Windows)
            {
                if (window == null)
                    continue;

                List<FrameworkElement> sortieOverviews;
                try
                {
                    sortieOverviews = new List<FrameworkElement>();
                    FindDescendantsOfType(window, SortieOverviewTypeName, sortieOverviews);
                }
                catch (Exception exception)
                {
                    Trace.WriteLine("[SortieTabLayout] Window scan failed: " + exception.Message);
                    continue;
                }

                foreach (var overview in sortieOverviews)
                {
                    try
                    {
                        ApplyLayout(overview, mode);
                    }
                    catch (Exception exception)
                    {
                        Trace.WriteLine("[SortieTabLayout] Applying sortie layout failed: " + exception.Message);
                    }
                }
            }
        }

        void ApplyLayout(FrameworkElement overview, SortieTabLayoutMode mode)
        {
            try
            {
                var battles = new List<FrameworkElement>();
                FindDescendantsOfType(overview, BattleTypeName, battles);

                foreach (var battle in battles)
                    ApplyBattleLayout(battle as Control, mode);

                // A newly selected Battle template may have created its nested
                // Information control after the first lookup. The next timer
                // tick handles it; existing Information views are handled here.
                var informationViews = new List<FrameworkElement>();
                FindDescendantsOfType(overview, BattleInformationTypeName, informationViews);

                foreach (var information in informationViews)
                    ApplyInformationLayout(information as Control, mode);
            }
            catch (Exception exception)
            {
                Trace.WriteLine("[SortieTabLayout] Applying layout failed: " + exception.Message);
            }
        }

        internal static void ApplyBattleLayout(Control control, SortieTabLayoutMode mode)
        {
            if (control == null)
                return;

            var initialized = IsBattleInitialized(control.DataContext);
            var baseTemplate = FindBaseTemplate(control.Style);
            var targetTemplate = GetLayoutTemplate(control.Style, mode);

            if (baseTemplate != null && targetTemplate != null)
            {
                // Keep a local Template binding instead of waiting for the
                // periodic scan. Battle.IsInitialized changes immediately when
                // combat data arrives, so the base/initialized switch is
                // immediate and cannot first flash the other ING layout.
                ApplyBattleTemplateBinding(control, baseTemplate, targetTemplate);
            }
            else if (initialized)
            {
                ApplyTemplateOverride(control, mode);
            }
            else if (control.ReadLocalValue(Control.TemplateProperty) != DependencyProperty.UnsetValue)
            {
                control.ClearValue(Control.TemplateProperty);
            }

            if (!initialized)
                ApplyBaseBattleLayout(control, mode);
        }

        static void ApplyBattleTemplateBinding(
            Control control,
            ControlTemplate baseTemplate,
            ControlTemplate targetTemplate)
        {
            var current = BindingOperations.GetBinding(control, Control.TemplateProperty);
            if (current != null)
            {
                var pair = current.ConverterParameter as BattleTemplatePair;
                if (pair != null &&
                    ReferenceEquals(pair.BaseTemplate, baseTemplate) &&
                    ReferenceEquals(pair.TargetTemplate, targetTemplate))
                {
                    return;
                }
            }

            var binding = new Binding("Battle.IsInitialized")
            {
                Converter = BattleTemplateConverter.Instance,
                ConverterParameter = new BattleTemplatePair(baseTemplate, targetTemplate),
                Mode = BindingMode.OneWay,
            };

            BindingOperations.SetBinding(control, Control.TemplateProperty, binding);
        }

        internal static void ApplyInformationLayout(Control control, SortieTabLayoutMode mode)
        {
            if (control == null)
                return;

            ApplyTemplateOverride(control, mode);
        }

        static void ApplyTemplateOverride(Control control, SortieTabLayoutMode mode)
        {
            var targetTemplate = GetLayoutTemplate(control.Style, mode);
            if (targetTemplate == null)
                return;

            if (control.ReadLocalValue(Control.TemplateProperty) == DependencyProperty.UnsetValue ||
                !ReferenceEquals(control.Template, targetTemplate))
            {
                control.Template = targetTemplate;
            }
        }

        static void ApplyBaseBattleLayout(Control control, SortieTabLayoutMode mode)
        {
            try
            {
                control.ApplyTemplate();

                var template = control.Template;
                if (template == null)
                    return;

                var grid = template.FindName("Grid", control) as FrameworkElement;
                var enemies = template.FindName("EnemyEncounters", control) as FrameworkElement;

                if (grid == null || enemies == null)
                    return;

                var aerialRaid = template.FindName("EnemyAerialRaid", control) as FrameworkElement;

                if (mode == SortieTabLayoutMode.Horizontal)
                {
                    // User "横版布局" = ING CurrentDock orientation Vertical
                    // (information above/below the game).
                    DockPanel.SetDock(grid, Dock.Left);
                    enemies.Margin = new Thickness(8, 0, 0, 0);

                    if (aerialRaid != null)
                        aerialRaid.Visibility = Visibility.Collapsed;
                }
                else
                {
                    // User "竖版布局" = ING CurrentDock orientation Horizontal
                    // (information left/right of the game). This is the base
                    // template without its Vertical trigger's setters.
                    DockPanel.SetDock(grid, Dock.Top);
                    enemies.Margin = new Thickness(0, 8, 0, 0);

                    if (aerialRaid != null)
                    {
                        var binding = new Binding(".")
                        {
                            Converter = CollapsedIfNullConverter.Instance,
                            FallbackValue = Visibility.Collapsed,
                        };
                        BindingOperations.SetBinding(aerialRaid, UIElement.VisibilityProperty, binding);
                    }
                }
            }
            catch (Exception exception)
            {
                Trace.WriteLine("[SortieTabLayout] Base battle layout failed: " + exception.Message);
            }
        }

        static ControlTemplate GetLayoutTemplate(Style style, SortieTabLayoutMode mode)
        {
            if (style == null)
                return null;

            var orientationValue = GetIngOrientationValue(mode);
            var triggerTemplate = FindTriggerTemplate(style, orientationValue);
            if (triggerTemplate != null)
                return triggerTemplate;

            return FindBaseTemplate(style);
        }

        // This returns ING's internal Orientation value, not the user-facing
        // layout name. ING's information-left/right ("竖版") branch is named
        // Horizontal because the dock group is horizontal.
        static string GetIngOrientationValue(SortieTabLayoutMode mode)
        {
            return mode == SortieTabLayoutMode.Horizontal ? "Vertical" : "Horizontal";
        }

        static ControlTemplate FindTriggerTemplate(Style style, string orientationValue)
        {
            var current = style;

            while (current != null)
            {
                foreach (var trigger in current.Triggers)
                {
                    if (!HasOrientationCondition(trigger, orientationValue))
                        continue;

                    foreach (var setter in EnumerateSetters(trigger))
                    {
                        if (setter.Property == null || setter.Property.Name != "Template")
                            continue;

                        var template = setter.Value as ControlTemplate;
                        if (template != null)
                            return template;
                    }
                }

                current = current.BasedOn;
            }

            return null;
        }

        static ControlTemplate FindBaseTemplate(Style style)
        {
            var current = style;

            while (current != null)
            {
                foreach (var setterBase in current.Setters)
                {
                    var setter = setterBase as Setter;
                    if (setter == null || setter.Property == null || setter.Property.Name != "Template")
                        continue;

                    var template = setter.Value as ControlTemplate;
                    if (template != null)
                        return template;
                }

                current = current.BasedOn;
            }

            return null;
        }

        static bool HasOrientationCondition(TriggerBase trigger, string orientationValue)
        {
            var dataTrigger = trigger as DataTrigger;
            if (dataTrigger != null)
                return IsOrientationValue(dataTrigger.Value, orientationValue);

            var multiDataTrigger = trigger as MultiDataTrigger;
            if (multiDataTrigger != null)
            {
                foreach (var condition in multiDataTrigger.Conditions)
                    if (IsOrientationValue(condition.Value, orientationValue))
                        return true;
            }

            return false;
        }

        static bool IsOrientationValue(object value, string orientationValue)
        {
            return value != null &&
                string.Equals(value.ToString(), orientationValue, StringComparison.Ordinal);
        }

        static IEnumerable<Setter> EnumerateSetters(TriggerBase trigger)
        {
            var triggerWithSetters = trigger as Trigger;
            if (triggerWithSetters != null)
            {
                foreach (var setterBase in triggerWithSetters.Setters)
                {
                    var setter = setterBase as Setter;
                    if (setter != null)
                        yield return setter;
                }
            }

            var dataTrigger = trigger as DataTrigger;
            if (dataTrigger != null)
            {
                foreach (var setterBase in dataTrigger.Setters)
                {
                    var setter = setterBase as Setter;
                    if (setter != null)
                        yield return setter;
                }
            }

            var multiDataTrigger = trigger as MultiDataTrigger;
            if (multiDataTrigger != null)
            {
                foreach (var setterBase in multiDataTrigger.Setters)
                {
                    var setter = setterBase as Setter;
                    if (setter != null)
                        yield return setter;
                }
            }

            var multiTrigger = trigger as MultiTrigger;
            if (multiTrigger != null)
            {
                foreach (var setterBase in multiTrigger.Setters)
                {
                    var setter = setterBase as Setter;
                    if (setter != null)
                        yield return setter;
                }
            }
        }

        static void FindDescendantsOfType(DependencyObject root, string typeName, List<FrameworkElement> results)
        {
            var stack = new Stack<DependencyObject>();

            var count = VisualTreeHelper.GetChildrenCount(root);
            for (var i = 0; i < count; i++)
                stack.Push(VisualTreeHelper.GetChild(root, i));

            while (stack.Count > 0)
            {
                var node = stack.Pop();
                var element = node as FrameworkElement;

                if (element != null && IsType(element, typeName))
                    results.Add(element);

                var childCount = VisualTreeHelper.GetChildrenCount(node);
                for (var i = 0; i < childCount; i++)
                    stack.Push(VisualTreeHelper.GetChild(node, i));
            }
        }

        static bool IsType(object value, string fullTypeName)
        {
            return value != null &&
                string.Equals(value.GetType().FullName, fullTypeName, StringComparison.Ordinal);
        }

        static bool IsBattleInitialized(object dataContext)
        {
            if (dataContext == null)
                return false;

            try
            {
                var type = dataContext.GetType();
                var battleProperty = type.GetProperty("Battle", BindingFlags.Public | BindingFlags.Instance);
                var battle = battleProperty == null ? dataContext : battleProperty.GetValue(dataContext, null);

                if (battle == null)
                    return false;

                var initializedProperty = battle.GetType().GetProperty("IsInitialized", BindingFlags.Public | BindingFlags.Instance);
                if (initializedProperty == null)
                    return false;

                var value = initializedProperty.GetValue(battle, null);
                return value is bool && (bool)value;
            }
            catch
            {
                return false;
            }
        }

        static SortieTabLayoutMode LoadMode()
        {
            string value;
            if (TryReadSetting(ModeDataStoreKey, out value))
                return ParseMode(value);

            if (TryReadSetting(LegacyModeDataStoreKey, out value))
            {
                var mode = ParseMode(value);
                SaveMode(mode);
                return mode;
            }

            return SortieTabLayoutMode.Vertical;
        }

        static SortieTabLayoutMode ParseMode(string value)
        {
            if (value == "horizontal" || value == "a" || value == "h")
                return SortieTabLayoutMode.Horizontal;

            return SortieTabLayoutMode.Vertical;
        }

        static bool TryReadSetting(string key, out string value)
        {
            value = null;

            try
            {
                byte[] content;
                if (!DataStore.TryGet(key, out content) || content == null)
                    return false;

                value = Encoding.UTF8.GetString(content).Trim().ToLowerInvariant();
                return value.Length > 0;
            }
            catch
            {
                return false;
            }
        }

        static void SaveMode(SortieTabLayoutMode mode)
        {
            try
            {
                DataStore.Set(ModeDataStoreKey, mode == SortieTabLayoutMode.Horizontal ? "horizontal" : "vertical");
            }
            catch
            {
            }
        }

        sealed class CollapsedIfNullConverter : IValueConverter
        {
            internal static readonly CollapsedIfNullConverter Instance = new CollapsedIfNullConverter();

            public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
            {
                return value == null ? Visibility.Collapsed : Visibility.Visible;
            }

            public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
            {
                throw new NotSupportedException();
            }
        }

        sealed class BattleTemplatePair
        {
            internal readonly ControlTemplate BaseTemplate;
            internal readonly ControlTemplate TargetTemplate;

            internal BattleTemplatePair(ControlTemplate baseTemplate, ControlTemplate targetTemplate)
            {
                BaseTemplate = baseTemplate;
                TargetTemplate = targetTemplate;
            }
        }

        sealed class BattleTemplateConverter : IValueConverter
        {
            internal static readonly BattleTemplateConverter Instance = new BattleTemplateConverter();

            public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
            {
                var pair = parameter as BattleTemplatePair;
                if (pair == null)
                    return DependencyProperty.UnsetValue;

                return value is bool && (bool)value ? pair.TargetTemplate : pair.BaseTemplate;
            }

            public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
            {
                throw new NotSupportedException();
            }
        }
    }
}
