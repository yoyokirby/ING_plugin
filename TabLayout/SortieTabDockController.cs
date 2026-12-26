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
        const int ToolClearConfirmationTicks = 2;
        const string DockStateStoreKey = "tablayout.sortie.dock";
        const string SideToolsStoreKey = "tablayout.side.tools";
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

        bool _hasSavedTools;
        double _savedToolWidth;
        readonly List<string> _savedToolNames = new List<string>();
        bool _toolsHandledThisSession;
        int _toolMissingTicks;
        DateTime _toolRestoreGraceUtc;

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
            double toolWidth;
            List<string> toolNames;
            var hasSavedTools = TryLoadSavedToolDock(out toolWidth, out toolNames);
            lock (_stateLock)
            {
                _hasSavedRightDock = hasSaved;
                _savedWidth = hasSaved ? width : 0;

                _savedToolNames.Clear();
                if (hasSavedTools && toolNames != null)
                    _savedToolNames.AddRange(toolNames);
                _hasSavedTools = _savedToolNames.Count > 0;
                _savedToolWidth = hasSavedTools ? toolWidth : 0;
            }

            _timer = new DispatcherTimer(DispatcherPriority.Background, _dispatcher)
            {
                Interval = TimeSpan.FromMilliseconds(TimerIntervalMilliseconds),
            };
            _timer.Tick += OnTimerTick;
            _timer.Start();

            TabLayoutLog.Write("Dock controller initialized; saved=" + (hasSaved ? DescribeDock(width) : "none") +
                "; tools=" + (_hasSavedTools ? DescribeToolDock(_savedToolWidth, toolNames) : "none"));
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

            var sortieRestorePending = _hasSavedRightDock && !_handledThisSession;
            if (_hasSavedTools && !_toolsHandledThisSession && !sortieRestorePending)
                TryRestoreSavedTools(targetZone, context);

            if (!_hasSavedTools || _toolsHandledThisSession)
                CaptureSideTools(targetZone, context);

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

        void TryRestoreSavedTools(DockableZone targetZone, GameInformationContext context)
        {
            var toolPanes = context != null ? context.ToolPanes : null;
            if (toolPanes == null)
                return;

            List<string> savedNames;
            double savedToolWidth;
            double savedSortieWidth;
            lock (_stateLock)
            {
                savedNames = new List<string>(_savedToolNames);
                savedToolWidth = _savedToolWidth;
                savedSortieWidth = _savedWidth;
            }
            if (savedNames.Count == 0)
                return;

            var rightHosts = FindRightDockedHosts(targetZone, context.SourceControl);
            AdvancedTabControl targetHost = null;
            for (var i = 0; i < rightHosts.Count; i++)
            {
                if (HostContainsAnyTool(rightHosts[i], toolPanes))
                {
                    targetHost = rightHosts[i];
                    break;
                }
            }

            if (targetHost == null)
            {
                var sortieHost = FindSortieHost(targetZone, context.SortieItem);
                if (sortieHost != null && sortieHost != context.SourceControl &&
                    IsRightDocked(sortieHost, targetZone))
                {
                    targetHost = sortieHost;
                }
            }

            var toolsToAdd = new List<object>();
            for (var i = 0; i < savedNames.Count; i++)
            {
                var tool = FindToolByName(toolPanes, savedNames[i]);
                if (tool == null)
                    continue;
                if (IsToolInAnyHost(tool, rightHosts))
                    continue;
                if (ContainsReference(toolsToAdd, tool))
                    continue;
                toolsToAdd.Add(tool);
            }

            if (toolsToAdd.Count > 0)
            {
                if (targetHost == null)
                {
                    var width = savedToolWidth > 0 ? savedToolWidth : savedSortieWidth;
                    if (width <= 0)
                        width = 400;
                    if (!TryDockToolItemsToRight(
                        targetZone,
                        targetZone.Content,
                        context.SourceControl,
                        toolsToAdd,
                        width))
                    {
                        return;
                    }
                }
                else
                {
                    if (!AddToolsToHost(targetHost, toolsToAdd))
                        return;
                }

                RemoveToolsFromMain(context, toolsToAdd);
            }

            lock (_stateLock)
            {
                _toolsHandledThisSession = true;
                _toolMissingTicks = 0;
                _toolRestoreGraceUtc = DateTime.UtcNow.AddSeconds(2);
            }

            TabLayoutLog.Write("Restored side-docked tools: " +
                DescribeToolNames(GetToolNames(toolsToAdd)) + "; width=" +
                savedToolWidth.ToString("0.##", CultureInfo.InvariantCulture) + " DIP");
            RaiseStateChanged();
        }

        internal static List<string> GetToolNames(IList tools)
        {
            var names = new List<string>();
            if (tools == null)
                return names;

            for (var i = 0; i < tools.Count; i++)
            {
                var name = GetToolName(tools[i]);
                if (!string.IsNullOrEmpty(name) && !names.Contains(name))
                    names.Add(name);
            }
            return names;
        }

        void CaptureSideTools(DockableZone targetZone, GameInformationContext context)
        {
            var toolPanes = context != null ? context.ToolPanes : null;
            if (toolPanes == null)
                return;

            var names = new List<string>();
            var width = 0.0;
            var hosts = FindRightDockedHosts(targetZone, context.SourceControl);
            for (var i = 0; i < hosts.Count; i++)
            {
                var host = hosts[i];
                var hostHasTools = false;
                foreach (var item in EnumerateHostItems(host))
                {
                    if (!IsToolPane(item, toolPanes))
                        continue;

                    hostHasTools = true;
                    var name = GetToolName(item);
                    if (!string.IsNullOrEmpty(name) && !names.Contains(name))
                        names.Add(name);
                }

                if (hostHasTools && width <= 0 && host.ActualWidth > 0)
                    width = host.ActualWidth;
            }

            if (names.Count > 0)
            {
                lock (_stateLock)
                {
                    _toolsHandledThisSession = true;
                    _toolMissingTicks = 0;
                }

                if (width <= 0)
                    return;

                bool changed;
                lock (_stateLock)
                {
                    changed = !_hasSavedTools ||
                        Math.Abs(_savedToolWidth - width) >= 0.5 ||
                        !NamesEqual(_savedToolNames, names);

                    if (changed)
                    {
                        _hasSavedTools = true;
                        _savedToolWidth = width;
                        _savedToolNames.Clear();
                        _savedToolNames.AddRange(names);
                    }
                }

                if (changed)
                {
                    SaveToolDockState(names, width);
                    TabLayoutLog.Write("Captured side-docked tools: " + DescribeToolDock(width, names));
                    RaiseStateChanged();
                }
                return;
            }

            bool hasSaved;
            bool handled;
            lock (_stateLock)
            {
                hasSaved = _hasSavedTools;
                handled = _toolsHandledThisSession;
            }

            if (!hasSaved || !handled)
                return;

            if (DateTime.UtcNow < _toolRestoreGraceUtc)
                return;

            _toolMissingTicks++;
            if (_toolMissingTicks >= ToolClearConfirmationTicks)
            {
                _toolMissingTicks = 0;
                ClearSavedToolDock();
            }
        }

        void ClearSavedToolDock()
        {
            lock (_stateLock)
            {
                _hasSavedTools = false;
                _savedToolWidth = 0;
                _savedToolNames.Clear();
                _toolsHandledThisSession = false;
                _toolMissingTicks = 0;
            }

            try
            {
                DataStore.Delete(SideToolsStoreKey);
            }
            catch (Exception exception)
            {
                TabLayoutLog.Write("Deleting saved side tools failed: " + exception.Message);
            }

            TabLayoutLog.Write("Side-docked tools were removed; cleared saved tool list.");
            RaiseStateChanged();
        }

        internal static bool TryDockToolItemsToRight(
            DockableZone targetZone,
            object oldContent,
            AdvancedTabControl sourceControl,
            IList tools,
            double width)
        {
            if (targetZone == null || oldContent == null || sourceControl == null ||
                tools == null || tools.Count == 0 || width <= 0 ||
                targetZone.DockingController == null)
            {
                return false;
            }

            AdvancedTabControl newHost = null;
            DockGroup newGroup = null;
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

                for (var i = 0; i < tools.Count; i++)
                    newHost.Items.Add(tools[i]);
                newHost.SelectedItem = tools[0];

                targetZone.SetCurrentValue(ContentControl.ContentProperty, newGroup);
                contentChanged = true;
                TabLayoutLog.Write("Moved side tools to a right-side DockGroup; width=" +
                    width.ToString("0.##", CultureInfo.InvariantCulture) + " DIP");
                return true;
            }
            catch (Exception exception)
            {
                TabLayoutLog.Write("Restoring side tools failed: " + exception);

                try
                {
                    if (contentChanged)
                        targetZone.SetCurrentValue(ContentControl.ContentProperty, oldContent);
                }
                catch (Exception rollbackException)
                {
                    TabLayoutLog.Write("Side tools rollback (content) failed: " + rollbackException.Message);
                }

                return false;
            }
        }

        static bool AddToolsToHost(AdvancedTabControl host, IList tools)
        {
            if (host == null || tools == null || tools.Count == 0)
                return true;

            try
            {
                var source = host.ItemsSource as IList;
                for (var i = 0; i < tools.Count; i++)
                {
                    var tool = tools[i];
                    if (source != null)
                    {
                        if (FindItemIndex(source, tool) < 0)
                            source.Add(tool);
                    }
                    else if (!host.Items.Contains(tool))
                    {
                        host.Items.Add(tool);
                    }
                }

                if (host.SelectedItem == null && tools.Count > 0)
                    host.SelectedItem = tools[0];
                return true;
            }
            catch (Exception exception)
            {
                TabLayoutLog.Write("Adding saved tools to a side host failed: " + exception.Message);
                return false;
            }
        }

        static void RemoveToolsFromMain(GameInformationContext context, IList tools)
        {
            if (context == null || tools == null || tools.Count == 0)
                return;

            IList list = null;
            try
            {
                list = context.SourceControl.ItemsSource as IList;
                if (list == null)
                    list = context.TabItems;
                if (list == null)
                    return;

                for (var i = 0; i < tools.Count; i++)
                {
                    var index = FindItemIndex(list, tools[i]);
                    if (index >= 0)
                        list.RemoveAt(index);
                }
            }
            catch (Exception exception)
            {
                TabLayoutLog.Write("Removing restored tools from the main tabs failed: " + exception.Message);
            }
        }

        static List<AdvancedTabControl> FindRightDockedHosts(
            DockableZone targetZone,
            AdvancedTabControl sourceControl)
        {
            var result = new List<AdvancedTabControl>();
            if (targetZone == null)
                return result;

            var controls = new List<AdvancedTabControl>();
            FindDescendants(targetZone, controls);
            for (var i = 0; i < controls.Count; i++)
            {
                var control = controls[i];
                if (ReferenceEquals(control, sourceControl))
                    continue;
                if (IsRightDocked(control, targetZone))
                    result.Add(control);
            }
            return result;
        }

        static bool HostContainsAnyTool(AdvancedTabControl host, IList toolPanes)
        {
            if (host == null || toolPanes == null)
                return false;

            foreach (var item in EnumerateHostItems(host))
            {
                if (IsToolPane(item, toolPanes))
                    return true;
            }
            return false;
        }

        static bool IsToolInAnyHost(object tool, IList hosts)
        {
            if (tool == null || hosts == null)
                return false;

            for (var i = 0; i < hosts.Count; i++)
            {
                var host = hosts[i] as AdvancedTabControl;
                if (host != null && ContainsItem(host, tool))
                    return true;
            }
            return false;
        }

        static IEnumerable EnumerateHostItems(AdvancedTabControl host)
        {
            if (host == null)
                return new object[0];

            var source = host.ItemsSource;
            if (source != null)
                return source;
            return host.Items;
        }

        static bool IsToolPane(object item, IList toolPanes)
        {
            if (item == null || toolPanes == null)
                return false;

            for (var i = 0; i < toolPanes.Count; i++)
            {
                if (ReferenceEquals(toolPanes[i], item))
                    return true;
            }
            return false;
        }

        static object FindToolByName(IList toolPanes, string name)
        {
            if (toolPanes == null || string.IsNullOrEmpty(name))
                return null;

            for (var i = 0; i < toolPanes.Count; i++)
            {
                var tool = toolPanes[i];
                if (string.Equals(GetToolName(tool), name, StringComparison.Ordinal))
                    return tool;
            }
            return null;
        }

        static string GetToolName(object tool)
        {
            if (tool == null)
                return null;

            try
            {
                var property = tool.GetType().GetProperty("Name", BindingFlags.Public | BindingFlags.Instance);
                return property != null ? property.GetValue(tool, null) as string : null;
            }
            catch
            {
                return null;
            }
        }

        static bool ContainsReference(IList list, object item)
        {
            return list != null && FindItemIndex(list, item) >= 0;
        }

        static bool NamesEqual(IList<string> left, IList<string> right)
        {
            if (left == null || right == null)
                return false;
            if (left.Count != right.Count)
                return false;
            for (var i = 0; i < left.Count; i++)
            {
                if (!string.Equals(left[i], right[i], StringComparison.Ordinal))
                    return false;
            }
            return true;
        }

        internal string GetToolDockStatusText()
        {
            bool hasSaved;
            bool handled;
            double width;
            List<string> names;
            lock (_stateLock)
            {
                hasSaved = _hasSavedTools;
                handled = _toolsHandledThisSession;
                width = _savedToolWidth;
                names = new List<string>(_savedToolNames);
            }

            if (!hasSaved)
            {
                return "尚未记录。打开工具页并把工具拖到右侧分栏并保持打开，插件会自动记住；下次启动会自动重新打开。";
            }

            var list = names.Count > 0 ? string.Join("、", names.ToArray()) : "无";
            if (!handled)
            {
                return string.Format(
                    CultureInfo.InvariantCulture,
                    "已记录侧栏工具（{0}）：{1}；等待游戏界面加载后恢复。",
                    names.Count,
                    list);
            }

            return string.Format(
                CultureInfo.InvariantCulture,
                "已记录侧栏工具（{0}）：{1}，侧栏宽度约 {2:0} px；下次启动会自动重新打开。",
                names.Count,
                list,
                width);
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

                    IList toolPanes = null;
                    var toolsProperty = type.GetProperty("Tools", BindingFlags.Public | BindingFlags.Instance);
                    if (toolsProperty != null)
                    {
                        var tools = toolsProperty.GetValue(dataContext, null);
                        if (tools != null)
                        {
                            var panesProperty = tools.GetType().GetProperty("ToolPanes", BindingFlags.Public | BindingFlags.Instance);
                            if (panesProperty != null)
                                toolPanes = panesProperty.GetValue(tools, null) as IList;
                        }
                    }

                    candidates.Add(new GameInformationContext
                    {
                        SourceControl = control,
                        ViewModel = dataContext,
                        TabItems = tabItems,
                        SortieItem = sortieItem,
                        ToolPanes = toolPanes,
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

        static bool TryLoadSavedToolDock(out double width, out List<string> names)
        {
            width = 0;
            names = new List<string>();

            try
            {
                byte[] content;
                if (!DataStore.TryGet(SideToolsStoreKey, out content) || content == null)
                    return false;

                return TryParseToolDockState(Encoding.UTF8.GetString(content), out width, out names);
            }
            catch (Exception exception)
            {
                TabLayoutLog.Write("Loading saved side tools failed: " + exception.Message);
                return false;
            }
        }

        static void SaveToolDockState(IList<string> names, double width)
        {
            try
            {
                if (names == null || names.Count == 0)
                {
                    DataStore.Delete(SideToolsStoreKey);
                    return;
                }

                DataStore.Set(SideToolsStoreKey, SerializeToolDockState(names, width));
            }
            catch (Exception exception)
            {
                TabLayoutLog.Write("Saving side tools failed: " + exception.Message);
            }
        }

        internal static string SerializeToolDockState(IList<string> names, double width)
        {
            var builder = new StringBuilder();
            builder.Append("right|")
                .Append(width.ToString("0.##", CultureInfo.InvariantCulture));
            if (names != null)
            {
                for (var i = 0; i < names.Count; i++)
                {
                    var name = names[i];
                    if (string.IsNullOrEmpty(name))
                        continue;
                    builder.Append('|').Append(Uri.EscapeDataString(name));
                }
            }
            return builder.ToString();
        }

        internal static bool TryParseToolDockState(
            string text,
            out double width,
            out List<string> names)
        {
            width = 0;
            names = new List<string>();

            if (string.IsNullOrWhiteSpace(text))
                return false;

            var parts = text.Trim().Split('|');
            if (parts.Length < 3)
                return false;
            if (!string.Equals(parts[0].Trim(), "right", StringComparison.OrdinalIgnoreCase))
                return false;
            if (!double.TryParse(parts[1].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out width) ||
                width <= 0)
            {
                return false;
            }

            for (var i = 2; i < parts.Length; i++)
            {
                string name;
                try
                {
                    name = Uri.UnescapeDataString(parts[i]);
                }
                catch
                {
                    continue;
                }

                if (!string.IsNullOrEmpty(name) && !names.Contains(name))
                    names.Add(name);
            }

            return names.Count > 0;
        }

        static string DescribeToolNames(IList<string> names)
        {
            if (names == null || names.Count == 0)
                return "none";

            var builder = new StringBuilder();
            for (var i = 0; i < names.Count; i++)
            {
                if (i > 0)
                    builder.Append("、");
                builder.Append(names[i]);
            }
            return builder.ToString();
        }

        static string DescribeToolDock(double width, IList<string> names)
        {
            return "right, width=" + width.ToString("0.##", CultureInfo.InvariantCulture) +
                " DIP, tools=[" + DescribeToolNames(names) + "]";
        }

        internal sealed class GameInformationContext
        {
            internal AdvancedTabControl SourceControl;
            internal object ViewModel;
            internal IList TabItems;
            internal object SortieItem;
            internal IList ToolPanes;
            internal bool IsInGameInformationView;
        }
    }
}
