using Sakuno.KanColle.Amatsukaze;
using Sakuno.UserInterface.Controls;
using Sakuno.UserInterface.Controls.Docking;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;

namespace Sakuno.KanColle.Amatsukaze.Plugin.TabLayout
{
    /// <summary>
    /// Remembers the player's manual "Sortie tab docked to the right" layout.
    /// The plugin never changes the default layout until such a layout has been
    /// observed once; after that, the right-side pane and its width are restored
    /// on the next start. Dragging the Sortie tab back into GameInformation
    /// clears the remembered layout.
    /// </summary>
    internal sealed class SortieTabDockController
    {
        const int TimerIntervalMilliseconds = 500;
        const int ClearConfirmationTicks = 2;
        const string DockStateStoreKey = "tablayout.sortie.dock";
        const string GameInformationViewTypeName = "Sakuno.KanColle.Amatsukaze.Views.GameInformation";

        static readonly object InstanceLock = new object();
        static SortieTabDockController s_Instance;

        readonly object _stateLock = new object();
        bool _initialized;
        Dispatcher _dispatcher;
        DispatcherTimer _timer;
        bool _hasSavedRightDock;
        double _savedWidth;
        bool _handledThisSession;
        int _rightDockMissingTicks;
        DateTime _lastWaitingLogUtc;
        string _lastWaitingLogMessage;

        internal static SortieTabDockController Instance
        {
            get
            {
                lock (InstanceLock)
                {
                    if (s_Instance == null)
                        s_Instance = new SortieTabDockController();

                    return s_Instance;
                }
            }
        }

        internal event EventHandler StateChanged;

        internal bool HasSavedRightDock
        {
            get
            {
                lock (_stateLock)
                    return _hasSavedRightDock;
            }
        }

        internal string GetStatusText()
        {
            bool hasSaved;
            bool handled;
            double width;

            lock (_stateLock)
            {
                hasSaved = _hasSavedRightDock;
                handled = _handledThisSession;
                width = _savedWidth;
            }

            if (!hasSaved)
                return "尚未记录。先把出击 Tab 拖到右侧并调整好宽度，插件会自动记住；之后启动会自动恢复。";

            if (!handled)
                return string.Format(
                    CultureInfo.InvariantCulture,
                    "已记录：出击 Tab 在右侧，宽度约 {0:0} px；等待游戏界面加载后恢复。",
                    width);

            return string.Format(
                CultureInfo.InvariantCulture,
                "已记录：出击 Tab 在右侧，宽度约 {0:0} px；启动时会自动恢复。",
                width);
        }

        internal void Initialize()
        {
            if (_initialized)
                return;

            _initialized = true;
            _dispatcher = Application.Current != null
                ? Application.Current.Dispatcher
                : Dispatcher.CurrentDispatcher;

            double width;
            var hasSaved = TryLoadSavedDock(out width);
            lock (_stateLock)
            {
                _hasSavedRightDock = hasSaved;
                _savedWidth = hasSaved ? width : 0;
            }

            _timer = new DispatcherTimer(DispatcherPriority.Background, _dispatcher)
            {
                Interval = TimeSpan.FromMilliseconds(TimerIntervalMilliseconds),
            };
            _timer.Tick += OnTimerTick;
            _timer.Start();

            TabLayoutLog.Write("Dock controller initialized; saved=" + (hasSaved ? DescribeDock(width) : "none"));
        }

        void OnTimerTick(object sender, EventArgs e)
        {
            if (_dispatcher == null || _dispatcher.HasShutdownStarted || _dispatcher.HasShutdownFinished)
                return;

            CheckDockStateSafely();
        }

        void CheckDockStateSafely()
        {
            try
            {
                CheckDockState();
            }
            catch (Exception exception)
            {
                TabLayoutLog.Write("Dock check failed: " + exception);
            }
        }

        void CheckDockState()
        {
            GameInformationContext context;
            if (!TryFindGameInformationContext(out context))
            {
                LogWaiting("GameInformation tab control not found");
                return;
            }

            var targetZone = FindAncestor<DockableZone>(context.SourceControl);
            if (targetZone == null)
            {
                LogWaiting("DockableZone not found");
                return;
            }

            // The final GamePage layout (after the browser is extracted/resized)
            // always has a DockGroup as the DockableZone content. Waiting avoids
            // docking into a transient template that ING is about to replace.
            if (!(targetZone.Content is DockGroup))
            {
                LogWaiting("DockableZone is not in its final DockGroup layout");
                return;
            }

            var host = FindSortieHost(targetZone, context.SortieItem);
            var rightDocked = host != null && host != context.SourceControl && IsRightDocked(host, targetZone);

            if (!_hasSavedRightDock)
            {
                // First run: wait until the player arranges the Sortie tab on the
                // right and remembers that arrangement (and its width).
                if (rightDocked)
                {
                    var width = host.ActualWidth;
                    if (width > 0)
                    {
                        lock (_stateLock)
                        {
                            _hasSavedRightDock = true;
                            _savedWidth = width;
                            _handledThisSession = true;
                        }

                        SaveDockState(width);
                        TabLayoutLog.Write("Captured right-docked Sortie tab; " + DescribeDock(width));
                        RaiseStateChanged();
                    }
                }

                return;
            }

            if (!_handledThisSession)
            {
                if (rightDocked)
                {
                    lock (_stateLock)
                        _handledThisSession = true;

                    TabLayoutLog.Write("Right-docked Sortie tab already present at startup; " + DescribeDock(host.ActualWidth));
                    RaiseStateChanged();
                    UpdateWidth(host);
                    return;
                }

                if (host == context.SourceControl)
                {
                    if (TryRestoreRightDock(targetZone, context))
                    {
                        lock (_stateLock)
                            _handledThisSession = true;

                        TabLayoutLog.Write("Restored right-docked Sortie tab; " + DescribeDock(_savedWidth));
                        RaiseStateChanged();
                    }
                    return;
                }

                // The tab is not in the main tab control and not right-docked in
                // the target DockableZone (for example, it is in a torn-off
                // window). Leave it alone.
                return;
            }

            // Already handled. Track subsequent width changes; if the player
            // moves the tab back into GameInformation, forget the saved layout.
            if (rightDocked)
            {
                _rightDockMissingTicks = 0;
                UpdateWidth(host);
                return;
            }

            if (host == context.SourceControl)
            {
                _rightDockMissingTicks++;
                if (_rightDockMissingTicks >= ClearConfirmationTicks)
                {
                    _rightDockMissingTicks = 0;
                    ClearSavedDock();
                }
            }
            else
            {
                _rightDockMissingTicks = 0;
            }
        }

        void UpdateWidth(AdvancedTabControl host)
        {
            var width = host.ActualWidth;
            if (width <= 0)
                return;

            bool changed;
            lock (_stateLock)
            {
                changed = Math.Abs(_savedWidth - width) >= 0.5;
                if (changed)
                    _savedWidth = width;
            }

            if (!changed)
                return;

            SaveDockState(width);
            TabLayoutLog.Write("Updated right-dock width; " + DescribeDock(width));
            RaiseStateChanged();
        }

        bool TryRestoreRightDock(DockableZone targetZone, GameInformationContext context)
        {
            var oldContent = targetZone.Content;
            if (!(oldContent is DockGroup) || targetZone.DockingController == null)
                return false;

            return TryDockSortieToRight(targetZone, oldContent, context.SourceControl, context.SortieItem, _savedWidth);
        }

        internal static bool TryDockSortieToRight(
            DockableZone targetZone,
            object oldContent,
            AdvancedTabControl sourceControl,
            object sortieItem,
            double width)
        {
            if (targetZone == null || oldContent == null || sourceControl == null || sortieItem == null || width <= 0 ||
                targetZone.DockingController == null)
            {
                return false;
            }

            AdvancedTabControl newHost = null;
            DockGroup newGroup = null;
            IList sourceItems = null;
            var originalIndex = -1;
            var itemRemoved = false;
            var itemAdded = false;
            var contentChanged = false;

            try
            {
                newHost = targetZone.DockingController.CreateHost(sourceControl, null);
                if (newHost == null)
                    return false;

                newGroup = new DockGroup
                {
                    Orientation = Orientation.Horizontal,
                };
                newGroup.FirstItem = oldContent;
                newGroup.SecondItem = newHost;
                newGroup.SecondItemLength = new GridLength(width, GridUnitType.Pixel);

                sourceItems = sourceControl.ItemsSource as IList;
                if (sourceItems == null)
                    sourceItems = sourceControl.Items;

                originalIndex = FindItemIndex(sourceItems, sortieItem);
                if (originalIndex < 0)
                    return false;

                sourceItems.RemoveAt(originalIndex);
                itemRemoved = true;
                newHost.Items.Add(sortieItem);
                itemAdded = true;
                newHost.SelectedItem = sortieItem;
                targetZone.SetCurrentValue(ContentControl.ContentProperty, newGroup);
                contentChanged = true;

                TabLayoutLog.Write("Moved Sortie tab to a right-side DockGroup; " + DescribeDock(width));
                return true;
            }
            catch (Exception exception)
            {
                TabLayoutLog.Write("Restoring dock failed: " + exception);

                try
                {
                    if (contentChanged)
                        targetZone.SetCurrentValue(ContentControl.ContentProperty, oldContent);
                }
                catch (Exception rollbackException)
                {
                    TabLayoutLog.Write("Dock rollback (content) failed: " + rollbackException.Message);
                }

                try
                {
                    if (itemAdded && newHost != null && newHost.Items.Contains(sortieItem))
                        newHost.Items.Remove(sortieItem);
                }
                catch (Exception rollbackException)
                {
                    TabLayoutLog.Write("Dock rollback (host item) failed: " + rollbackException.Message);
                }

                try
                {
                    if (itemRemoved && sourceItems != null && originalIndex >= 0 && originalIndex <= sourceItems.Count &&
                        FindItemIndex(sourceItems, sortieItem) < 0)
                    {
                        sourceItems.Insert(originalIndex, sortieItem);
                    }
                }
                catch (Exception rollbackException)
                {
                    TabLayoutLog.Write("Dock rollback (source item) failed: " + rollbackException.Message);
                }

                return false;
            }
        }

        void ClearSavedDock()
        {
            lock (_stateLock)
            {
                _hasSavedRightDock = false;
                _savedWidth = 0;
                _handledThisSession = false;
            }

            try
            {
                DataStore.Delete(DockStateStoreKey);
            }
            catch (Exception exception)
            {
                TabLayoutLog.Write("Deleting saved dock state failed: " + exception.Message);
            }

            TabLayoutLog.Write("Sortie tab returned to the main GameInformation tab control; cleared saved dock state.");
            RaiseStateChanged();
        }

        internal static bool TryFindGameInformationContext(out GameInformationContext context)
        {
            context = null;

            var application = Application.Current;
            if (application == null)
                return false;

            var candidates = new List<GameInformationContext>();

            foreach (Window window in application.Windows)
            {
                if (window != null)
                    CollectGameInformationCandidates(window, candidates);
            }

            if (candidates.Count == 0)
                return false;

            foreach (var candidate in candidates)
            {
                if (ReferenceEquals(candidate.SourceControl.ItemsSource, candidate.TabItems))
                {
                    context = candidate;
                    return true;
                }
            }

            GameInformationContext best = null;
            var bestCount = -1;

            foreach (var candidate in candidates)
            {
                if (!candidate.IsInGameInformationView)
                    continue;

                var count = GetControlItemCount(candidate.SourceControl);
                if (count > bestCount)
                {
                    best = candidate;
                    bestCount = count;
                }
            }

            if (best != null)
            {
                context = best;
                return true;
            }

            foreach (var candidate in candidates)
            {
                var count = GetControlItemCount(candidate.SourceControl);
                if (count > bestCount)
                {
                    best = candidate;
                    bestCount = count;
                }
            }

            if (best == null)
                return false;

            context = best;
            return true;
        }

        static void CollectGameInformationCandidates(DependencyObject root, List<GameInformationContext> candidates)
        {
            var controls = new List<AdvancedTabControl>();
            FindDescendants(root, controls);

            foreach (var control in controls)
            {
                var dataContext = control.DataContext;
                if (dataContext == null)
                    continue;

                try
                {
                    var type = dataContext.GetType();
                    var tabItemsProperty = type.GetProperty("TabItems", BindingFlags.Public | BindingFlags.Instance);
                    var sortieProperty = type.GetProperty("Sortie", BindingFlags.Public | BindingFlags.Instance);
                    if (tabItemsProperty == null || sortieProperty == null)
                        continue;

                    var tabItems = tabItemsProperty.GetValue(dataContext, null) as IList;
                    var sortieItem = sortieProperty.GetValue(dataContext, null);
                    if (tabItems == null || sortieItem == null)
                        continue;

                    candidates.Add(new GameInformationContext
                    {
                        SourceControl = control,
                        ViewModel = dataContext,
                        TabItems = tabItems,
                        SortieItem = sortieItem,
                        IsInGameInformationView = FindAncestorByTypeName(control, GameInformationViewTypeName) != null,
                    });
                }
                catch
                {
                    // Not a usable tab control; try the next one.
                }
            }
        }

        static AdvancedTabControl FindSortieHost(DockableZone targetZone, object sortieItem)
        {
            var controls = new List<AdvancedTabControl>();
            FindDescendants(targetZone, controls);

            foreach (var control in controls)
            {
                if (ContainsItem(control, sortieItem))
                    return control;
            }

            return null;
        }

        static bool ContainsItem(AdvancedTabControl control, object item)
        {
            var source = control.ItemsSource;
            if (source != null)
            {
                var list = source as IList;
                if (list != null)
                    return list.Contains(item);

                foreach (var candidate in source)
                {
                    if (ReferenceEquals(candidate, item))
                        return true;
                }

                return false;
            }

            return control.Items.Contains(item);
        }

        static bool IsRightDocked(AdvancedTabControl host, DockableZone targetZone)
        {
            var current = (DependencyObject)host;

            while (current != null && !ReferenceEquals(current, targetZone))
            {
                var group = current as DockGroup;
                if (group != null &&
                    group.Orientation == Orientation.Horizontal &&
                    ReferenceEquals(group.SecondItem, host))
                {
                    return true;
                }

                current = VisualTreeHelper.GetParent(current);
            }

            return false;
        }

        static T FindAncestor<T>(DependencyObject start) where T : DependencyObject
        {
            var current = start;

            while (current != null)
            {
                var result = current as T;
                if (result != null)
                    return result;

                current = VisualTreeHelper.GetParent(current);
            }

            return null;
        }

        static DependencyObject FindAncestorByTypeName(DependencyObject start, string typeName)
        {
            var current = start;

            while (current != null)
            {
                if (current.GetType().FullName == typeName)
                    return current;

                current = VisualTreeHelper.GetParent(current);
            }

            return null;
        }

        static int GetControlItemCount(AdvancedTabControl control)
        {
            try
            {
                var source = control.ItemsSource as IList;
                if (source != null)
                    return source.Count;

                return control.Items.Count;
            }
            catch
            {
                return -1;
            }
        }

        static int FindItemIndex(IList items, object item)
        {
            for (var i = 0; i < items.Count; i++)
            {
                if (ReferenceEquals(items[i], item))
                    return i;
            }

            return -1;
        }

        static void FindDescendants<T>(DependencyObject root, List<T> results) where T : DependencyObject
        {
            var stack = new Stack<DependencyObject>();
            var count = VisualTreeHelper.GetChildrenCount(root);

            for (var i = 0; i < count; i++)
                stack.Push(VisualTreeHelper.GetChild(root, i));

            while (stack.Count > 0)
            {
                var node = stack.Pop();
                var match = node as T;
                if (match != null)
                    results.Add(match);

                var childCount = VisualTreeHelper.GetChildrenCount(node);
                for (var i = 0; i < childCount; i++)
                    stack.Push(VisualTreeHelper.GetChild(node, i));
            }
        }

        void LogWaiting(string message)
        {
            var now = DateTime.UtcNow;
            if (_lastWaitingLogMessage == message && now - _lastWaitingLogUtc < TimeSpan.FromSeconds(5))
                return;

            _lastWaitingLogMessage = message;
            _lastWaitingLogUtc = now;
            TabLayoutLog.Write("Waiting to restore/capture dock: " + message);
        }

        void RaiseStateChanged()
        {
            var handler = StateChanged;
            if (handler == null)
                return;

            try
            {
                handler(this, EventArgs.Empty);
            }
            catch (Exception exception)
            {
                TabLayoutLog.Write("Dock state notification failed: " + exception.Message);
            }
        }

        static bool TryLoadSavedDock(out double width)
        {
            width = 0;

            try
            {
                byte[] content;
                if (!DataStore.TryGet(DockStateStoreKey, out content) || content == null)
                    return false;

                var text = Encoding.UTF8.GetString(content).Trim();
                var separator = text.IndexOf('|');
                if (separator <= 0)
                    return false;

                var side = text.Substring(0, separator).Trim().ToLowerInvariant();
                if (side != "right")
                    return false;

                return double.TryParse(
                    text.Substring(separator + 1).Trim(),
                    NumberStyles.Float,
                    CultureInfo.InvariantCulture,
                    out width) && width > 0;
            }
            catch
            {
                return false;
            }
        }

        static void SaveDockState(double width)
        {
            try
            {
                var storableWidth = width.ToString("0.##", CultureInfo.InvariantCulture);
                DataStore.Set(DockStateStoreKey, "right|" + storableWidth);
            }
            catch (Exception exception)
            {
                TabLayoutLog.Write("Saving dock state failed: " + exception.Message);
            }
        }

        static string DescribeDock(double width)
        {
            return "right, width=" + width.ToString("0.##", CultureInfo.InvariantCulture) + " DIP";
        }

        internal sealed class GameInformationContext
        {
            internal AdvancedTabControl SourceControl;
            internal object ViewModel;
            internal IList TabItems;
            internal object SortieItem;
            internal bool IsInGameInformationView;
        }
    }
}
