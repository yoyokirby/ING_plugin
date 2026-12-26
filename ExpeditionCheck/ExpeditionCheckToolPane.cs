using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace Sakuno.KanColle.Amatsukaze.Plugin.ExpeditionCheck
{
    internal sealed class ExpeditionCheckToolPane : UserControl
    {
        static readonly SolidColorBrush RootBrush = Brush(0x1B, 0x1B, 0x1C);
        static readonly SolidColorBrush HeaderBrush = Brush(0x2D, 0x2D, 0x30);
        static readonly SolidColorBrush SectionBrush = Brush(0x2D, 0x2D, 0x30);
        static readonly SolidColorBrush PanelBrush = Brush(0x2D, 0x2D, 0x30);
        static readonly SolidColorBrush AreaBrush = Brush(0x25, 0x25, 0x26);
        static readonly SolidColorBrush ChipBrush = Brush(0x00, 0x7A, 0xCC);
        static readonly SolidColorBrush InactiveChipBrush = Brush(0x2D, 0x2D, 0x30);
        static readonly SolidColorBrush CodeBrush = Brush(0x3F, 0x3F, 0x46);
        static readonly SolidColorBrush SchemeBrush = Brush(0x25, 0x25, 0x26);
        static readonly SolidColorBrush MainBrush = Brush(0xC8, 0xC8, 0xC8);
        static readonly SolidColorBrush MutedBrush = Brush(0x9A, 0x9A, 0x9A);
        static readonly SolidColorBrush AccentBrush = Brush(0x4E, 0xA1, 0xE0);
        static readonly SolidColorBrush GoldBrush = Brush(0xF2, 0xC9, 0x4C);
        static readonly SolidColorBrush FailFgBrush = Brush(0xFF, 0x9F, 0x9F);
        static readonly SolidColorBrush FailBgBrush = Brush(0x4A, 0x22, 0x28);
        static readonly SolidColorBrush PassFgBrush = Brush(0xB7, 0xF7, 0xC8);
        static readonly SolidColorBrush PassBgBrush = Brush(0x17, 0x3F, 0x2A);
        static readonly SolidColorBrush GoldFgBrush = Brush(0xFF, 0xD8, 0x6B);
        static readonly SolidColorBrush GoldBgBrush = Brush(0x3C, 0x35, 0x20);
        static readonly SolidColorBrush CheckOkBrush = Brush(0x6F, 0xCF, 0x97);
        static readonly SolidColorBrush CheckFailBrush = Brush(0xEB, 0x57, 0x57);
        static readonly SolidColorBrush BannerPassBrush = Brush(0x1F, 0x6B, 0x3A);
        static readonly SolidColorBrush BannerFailBrush = Brush(0xC4, 0x40, 0x4A);
        static readonly SolidColorBrush BannerGoldBrush = Brush(0x8A, 0x6C, 0x1C);
        static readonly SolidColorBrush BannerNeutralBrush = Brush(0x3F, 0x3F, 0x46);
        static readonly SolidColorBrush RowBorderBrush = Brush(0x3F, 0x3F, 0x46);

        static readonly int[] FilterAreas = { 0, 1, 2, 3, 7, 4, 5, -1 };
        static readonly string[] FilterLabels = { "全", "1", "2", "3", "7", "4", "5", "他" };
        static readonly int[] CheckDeckIDs = { 2, 3, 4 };

        readonly DispatcherTimer _timer;
        readonly DispatcherTimer _smoothScrollTimer;

        List<ExpeditionRequirement> _requirements;
        ExpeditionState _state = new ExpeditionState();
        string _stateSignature = "<unseen>";
        int _activeArea;
        ExpeditionRequirement _detailRequirement;
        int _detailDeckID;
        bool _loaded;

        StackPanel _listHost;
        ScrollViewer _listScroll;
        WrapPanel _filterHost;
        TextBlock _listEmptyText;
        Grid _listView;
        Grid _detailView;
        Border _detailHeaderHost;
        StackPanel _detailHost;
        ScrollViewer _detailScroll;
        ScrollViewer _smoothScrollViewer;
        double _scrollTarget;

        internal ExpeditionCheckToolPane()
        {
            Background = RootBrush;
            Focusable = true;

            _timer = new DispatcherTimer();
            _timer.Interval = TimeSpan.FromSeconds(1);
            _timer.Tick += OnTimerTick;

            _smoothScrollTimer = new DispatcherTimer(DispatcherPriority.Input);
            _smoothScrollTimer.Interval = TimeSpan.FromMilliseconds(16);
            _smoothScrollTimer.Tick += OnSmoothScrollTick;

            Loaded += OnLoaded;
            Unloaded += OnUnloaded;

            InitializePage();
        }

        void InitializePage()
        {
            try
            {
                if (_requirements == null)
                    _requirements = ExpeditionRequirementData.Load();
                if (_requirements.Count == 0)
                    throw new InvalidOperationException("Expedition requirement data is empty.");

                BuildPage();
                ExpeditionCheckLog.Write("ExpeditionCheck page initialized with " +
                    _requirements.Count.ToString(CultureInfo.InvariantCulture) + " expeditions.");
            }
            catch (Exception exception)
            {
                _requirements = null;
                ExpeditionCheckLog.Write("ExpeditionCheck page initialization failed: " + exception);
                Content = BuildErrorPage(exception.Message);
            }
        }

        void BuildPage()
        {
            _timer.Stop();
            StopSmoothScroll();
            _state = new ExpeditionState();
            _stateSignature = "<unseen>";
            _activeArea = 0;
            _detailRequirement = null;
            _detailDeckID = 0;

            var root = new Grid { Background = RootBrush };
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

            var header = new Border
            {
                Background = HeaderBrush,
                Height = 52,
                Padding = new Thickness(14, 4, 14, 4),
            };
            Grid.SetRow(header, 0);
            root.Children.Add(header);

            var headerGrid = new Grid();
            headerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            headerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            header.Child = headerGrid;

            var title = Text("远征检查", 19, MainBrush, FontWeights.Bold);
            title.VerticalAlignment = VerticalAlignment.Center;
            headerGrid.Children.Add(title);

            var hint = Text("第 2 / 第 3 / 第 4 舰队", 14, MutedBrush, FontWeights.Normal);
            hint.VerticalAlignment = VerticalAlignment.Center;
            Grid.SetColumn(hint, 1);
            headerGrid.Children.Add(hint);

            var body = new Grid();
            Grid.SetRow(body, 1);
            root.Children.Add(body);

            BuildListView(body);
            BuildDetailView(body);
            Content = root;

            if (_loaded)
                _timer.Start();

            RefreshFleet(true);
            ShowList();
        }

        FrameworkElement BuildErrorPage(string message)
        {
            var errorPanel = new StackPanel
            {
                VerticalAlignment = VerticalAlignment.Center,
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(24),
            };
            errorPanel.Children.Add(Text("远征数据加载失败", 18, FailFgBrush, FontWeights.Bold));
            errorPanel.Children.Add(Text(message ?? string.Empty, 14, MutedBrush, FontWeights.Normal));
            var retry = FlatButton("重试", AccentBrush, 16);
            retry.Margin = new Thickness(0, 14, 0, 0);
            retry.Click += OnRetryClick;
            errorPanel.Children.Add(retry);
            return new Grid { Background = RootBrush, Children = { errorPanel } };
        }

        void BuildListView(Grid body)
        {
            _listView = new Grid();
            _listView.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            _listView.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            body.Children.Add(_listView);

            var areaBar = new Border
            {
                Background = AreaBrush,
                Padding = new Thickness(10, 6, 10, 7),
            };
            Grid.SetRow(areaBar, 0);
            _listView.Children.Add(areaBar);

            var areaPanel = new StackPanel();
            areaBar.Child = areaPanel;

            var areaHeader = new Grid();
            areaHeader.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            areaHeader.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            areaHeader.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            areaPanel.Children.Add(areaHeader);

            var areaTitle = Text("远征判定", 16, MainBrush, FontWeights.SemiBold);
            areaTitle.VerticalAlignment = VerticalAlignment.Center;
            areaHeader.Children.Add(areaTitle);

            var areaHint = Text("徽章从左到右：第 2 / 第 3 / 第 4 舰队", 13, MutedBrush, FontWeights.Normal);
            areaHint.VerticalAlignment = VerticalAlignment.Center;
            Grid.SetColumn(areaHint, 2);
            areaHeader.Children.Add(areaHint);

            _filterHost = new WrapPanel
            {
                Margin = new Thickness(0, 6, 0, 0),
            };
            areaPanel.Children.Add(_filterHost);

            _listScroll = new ScrollViewer
            {
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
                CanContentScroll = false,
                PanningMode = PanningMode.VerticalOnly,
                Padding = new Thickness(8, 6, 4, 8),
            };
            _listScroll.PreviewMouseWheel += OnScrollPreviewMouseWheel;
            Grid.SetRow(_listScroll, 1);
            _listView.Children.Add(_listScroll);

            _listHost = new StackPanel();
            _listScroll.Content = _listHost;

            _listEmptyText = Text("无远征数据", 15, MutedBrush, FontWeights.Normal);
            _listEmptyText.HorizontalAlignment = HorizontalAlignment.Center;
            _listEmptyText.Margin = new Thickness(0, 24, 0, 0);
            _listEmptyText.Visibility = Visibility.Collapsed;
        }

        void BuildDetailView(Grid body)
        {
            _detailView = new Grid
            {
                Visibility = Visibility.Collapsed,
            };
            _detailView.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            _detailView.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            body.Children.Add(_detailView);

            _detailHeaderHost = new Border
            {
                Background = AreaBrush,
                Height = 44,
                Padding = new Thickness(8, 0, 10, 0),
            };
            Grid.SetRow(_detailHeaderHost, 0);
            _detailView.Children.Add(_detailHeaderHost);

            _detailScroll = new ScrollViewer
            {
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
                CanContentScroll = false,
                PanningMode = PanningMode.VerticalOnly,
                Padding = new Thickness(8, 8, 4, 12),
            };
            _detailScroll.PreviewMouseWheel += OnScrollPreviewMouseWheel;
            Grid.SetRow(_detailScroll, 1);
            _detailView.Children.Add(_detailScroll);

            _detailHost = new StackPanel();
            _detailScroll.Content = _detailHost;
        }

        void OnLoaded(object sender, RoutedEventArgs e)
        {
            _loaded = true;
            if (_requirements != null)
            {
                _timer.Start();
                RefreshFleet(true);
            }
        }

        void OnUnloaded(object sender, RoutedEventArgs e)
        {
            _loaded = false;
            _timer.Stop();
            StopSmoothScroll();
        }

        void OnTimerTick(object sender, EventArgs e)
        {
            if (_loaded)
                RefreshFleet(false);
        }

        void OnScrollPreviewMouseWheel(object sender, MouseWheelEventArgs e)
        {
            var scroll = sender as ScrollViewer;
            if (scroll == null || e.Delta == 0)
                return;
            if ((Keyboard.Modifiers & ModifierKeys.Control) != 0)
                return;
            if (scroll.ScrollableHeight <= 0)
                return;

            e.Handled = true;
            if (!_smoothScrollTimer.IsEnabled || !ReferenceEquals(_smoothScrollViewer, scroll))
            {
                _smoothScrollTimer.Stop();
                _smoothScrollViewer = scroll;
                _scrollTarget = scroll.VerticalOffset;
            }

            // Move 56 DIP per wheel notch and smooth the remaining distance.
            // Without this, WPF's logical scrolling advances one expedition row
            // at a time when the content is a StackPanel.
            _scrollTarget -= (e.Delta / 120.0) * 56.0;
            _scrollTarget = ClampScrollTarget(scroll, _scrollTarget);

            if (!_smoothScrollTimer.IsEnabled)
                _smoothScrollTimer.Start();
        }

        void OnSmoothScrollTick(object sender, EventArgs e)
        {
            var scroll = _smoothScrollViewer;
            if (scroll == null)
            {
                _smoothScrollTimer.Stop();
                return;
            }

            _scrollTarget = ClampScrollTarget(scroll, _scrollTarget);
            var current = scroll.VerticalOffset;
            var difference = _scrollTarget - current;
            if (Math.Abs(difference) < 0.5)
            {
                scroll.ScrollToVerticalOffset(_scrollTarget);
                _smoothScrollTimer.Stop();
                return;
            }

            scroll.ScrollToVerticalOffset(current + difference * 0.28);
        }

        static double ClampScrollTarget(ScrollViewer scroll, double target)
        {
            if (scroll == null)
                return 0;

            var maximum = Math.Max(0, scroll.ScrollableHeight);
            if (target < 0)
                return 0;
            if (target > maximum)
                return maximum;
            return target;
        }

        void StopSmoothScroll()
        {
            _smoothScrollTimer.Stop();
            if (_smoothScrollViewer != null)
                _scrollTarget = _smoothScrollViewer.VerticalOffset;
            _smoothScrollViewer = null;
        }

        void OnRetryClick(object sender, RoutedEventArgs e)
        {
            InitializePage();
        }

        void RefreshFleet(bool force)
        {
            if (_requirements == null)
                return;

            var state = ExpeditionFleetSnapshotBuilder.Build();
            var signature = StateSignature(state);
            if (!force && signature == _stateSignature)
                return;

            _stateSignature = signature;
            _state = state;

            if (_detailRequirement != null)
                BuildDetail();
            else
                RebuildList();
        }

        void BuildAreaBar()
        {
            _filterHost.Children.Clear();
            for (var i = 0; i < FilterAreas.Length; i++)
            {
                var area = FilterAreas[i];
                var selected = area == _activeArea;
                var button = new Button
                {
                    Content = FilterLabels[i],
                    MinWidth = 38,
                    Height = 32,
                    Margin = new Thickness(0, 0, 5, 0),
                    Padding = new Thickness(8, 0, 8, 0),
                    FontSize = 15,
                    FontWeight = selected ? FontWeights.Bold : FontWeights.Normal,
                    Foreground = selected ? Brushes.White : MainBrush,
                    Background = selected ? ChipBrush : InactiveChipBrush,
                    BorderThickness = new Thickness(0),
                    Cursor = Cursors.Hand,
                };
                var areaCopy = area;
                button.Click += delegate
                {
                    _activeArea = areaCopy;
                    BuildAreaBar();
                    RebuildList();
                    _listScroll.ScrollToTop();
                };
                _filterHost.Children.Add(button);
            }
        }

        void ShowList()
        {
            if (_listView == null)
                return;
            _listView.Visibility = Visibility.Visible;
            _detailView.Visibility = Visibility.Collapsed;
            BuildAreaBar();
            RebuildList();
        }

        void OpenDetail(ExpeditionRequirement requirement, int deckId)
        {
            StopSmoothScroll();
            _detailRequirement = requirement;
            _detailDeckID = deckId;
            _listView.Visibility = Visibility.Collapsed;
            _detailView.Visibility = Visibility.Visible;
            BuildDetail();
            _detailScroll.ScrollToTop();
        }

        void BackToList()
        {
            StopSmoothScroll();
            _detailRequirement = null;
            _detailDeckID = 0;
            _detailHost.Children.Clear();
            _detailHeaderHost.Child = null;
            ShowList();
        }

        void RebuildList()
        {
            if (_requirements == null || _listHost == null)
                return;

            StopSmoothScroll();
            var scrollOffset = _listScroll != null ? _listScroll.VerticalOffset : 0;
            _listHost.Children.Clear();

            var visible = _requirements.Where(Filter).ToList();
            if (visible.Count == 0)
            {
                _listHost.Children.Add(_listEmptyText);
                _listEmptyText.Visibility = Visibility.Visible;
                return;
            }

            for (var i = 0; i < visible.Count; i++)
                _listHost.Children.Add(BuildMissionRow(visible[i]));

            if (_listScroll != null && scrollOffset > 0)
                _listScroll.ScrollToVerticalOffset(scrollOffset);
        }

        bool Filter(ExpeditionRequirement req)
        {
            if (_activeArea == 0)
                return true;
            if (_activeArea == -1)
                return !ExpeditionCheckEvaluator.IsKnownExpeditionArea(req.Area);
            return req.Area == _activeArea;
        }

        FrameworkElement BuildMissionRow(ExpeditionRequirement req)
        {
            var row = new Border
            {
                Background = SectionBrush,
                Padding = new Thickness(8, 7, 8, 7),
                Margin = new Thickness(0, 0, 0, 1),
                Child = BuildMissionRowContent(req),
            };
            return row;
        }

        FrameworkElement BuildMissionRowContent(ExpeditionRequirement req)
        {
            var panel = new StackPanel();
            var line = new Grid();
            line.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            line.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            line.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            panel.Children.Add(line);

            var code = CodeBadge(req.Code);
            code.VerticalAlignment = VerticalAlignment.Center;
            line.Children.Add(code);

            var name = Text(req.DisplayName, 15, MainBrush, FontWeights.Normal);
            name.VerticalAlignment = VerticalAlignment.Center;
            name.TextTrimming = TextTrimming.CharacterEllipsis;
            name.TextWrapping = TextWrapping.NoWrap;
            name.Margin = new Thickness(6, 0, 0, 0);
            Grid.SetColumn(name, 1);
            line.Children.Add(name);

            var reward = Text(req.FormatReward(), 13, AccentBrush, FontWeights.Normal);
            reward.VerticalAlignment = VerticalAlignment.Center;
            reward.Margin = new Thickness(8, 0, 0, 0);
            Grid.SetColumn(reward, 2);
            line.Children.Add(reward);

            var badges = new Grid
            {
                Margin = new Thickness(0, 5, 0, 0),
            };
            for (var i = 0; i < CheckDeckIDs.Length; i++)
                badges.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            panel.Children.Add(badges);

            for (var i = 0; i < CheckDeckIDs.Length; i++)
            {
                var deckId = CheckDeckIDs[i];
                var result = ExpeditionCheckEvaluator.Evaluate(req, deckId, _state);
                var badge = BuildDeckBadge(req, deckId, result);
                Grid.SetColumn(badge, i);
                badges.Children.Add(badge);
            }

            return panel;
        }

        FrameworkElement BuildDeckBadge(
            ExpeditionRequirement req,
            int deckId,
            ExpeditionCheckResult result)
        {
            var text = BadgeText(result);
            var note = result.OK ? result.BigSuccess.Note : string.Empty;
            Brush foreground;
            Brush background;
            if (!result.OK)
            {
                foreground = FailFgBrush;
                background = FailBgBrush;
            }
            else if (result.BigSuccess.OK)
            {
                foreground = GoldFgBrush;
                background = GoldBgBrush;
            }
            else
            {
                foreground = PassFgBrush;
                background = PassBgBrush;
            }

            var content = new StackPanel
            {
                VerticalAlignment = VerticalAlignment.Center,
                HorizontalAlignment = HorizontalAlignment.Center,
            };
            var status = Text(text, 13, foreground, FontWeights.Medium);
            status.HorizontalAlignment = HorizontalAlignment.Center;
            status.TextTrimming = TextTrimming.CharacterEllipsis;
            status.TextWrapping = TextWrapping.NoWrap;
            content.Children.Add(status);
            if (!string.IsNullOrEmpty(note))
            {
                var noteText = Text(note, 11, MutedBrush, FontWeights.Normal);
                noteText.HorizontalAlignment = HorizontalAlignment.Center;
                noteText.TextTrimming = TextTrimming.CharacterEllipsis;
                noteText.TextWrapping = TextWrapping.NoWrap;
                content.Children.Add(noteText);
            }

            var button = new Button
            {
                Content = content,
                Height = 50,
                Margin = new Thickness(2, 0, 2, 0),
                Padding = new Thickness(4, 2, 4, 2),
                Background = background,
                BorderThickness = new Thickness(0),
                ToolTip = "第" + deckId.ToString(CultureInfo.InvariantCulture) + "舰队",
                Cursor = Cursors.Hand,
                HorizontalContentAlignment = HorizontalAlignment.Stretch,
            };
            button.Click += delegate { OpenDetail(req, deckId); };
            return button;
        }

        static string BadgeText(ExpeditionCheckResult result)
        {
            if (!result.OK)
                return MissingText(result);

            if (result.BigSuccess.OK)
                return "大成功";

            if (result.BigSuccess.Rate > 0)
                return "大成功" + ExpeditionCheckEvaluator.FormatBigSuccessRate(result.BigSuccess.Rate);

            return "可成功";
        }

        static string MissingText(ExpeditionCheckResult result)
        {
            if (result.Missing.Count == 0)
                return "OK";
            return string.Join(" ", result.Missing.Take(2).ToArray());
        }

        void BuildDetail()
        {
            if (_detailRequirement == null || _detailHost == null)
                return;

            StopSmoothScroll();
            var scrollOffset = _detailScroll != null ? _detailScroll.VerticalOffset : 0;
            var requirement = _detailRequirement;
            var result = ExpeditionCheckEvaluator.Evaluate(requirement, _detailDeckID, _state);

            _detailHeaderHost.Child = BuildDetailHeader(requirement, _detailDeckID);
            _detailHost.Children.Clear();

            var content = new StackPanel();
            _detailHost.Children.Add(content);

            content.Children.Add(BuildBanner(
                result.OK ? "常规检查: 通过" : "常规检查: 未通过",
                result.OK,
                result.OK ? BannerPassBrush : BannerFailBrush));

            var itemsBorder = new Border
            {
                Margin = new Thickness(0, 8, 0, 0),
                Background = SectionBrush,
                CornerRadius = new CornerRadius(6),
                ClipToBounds = true,
                Child = BuildCheckItems(result.Items),
            };
            content.Children.Add(itemsBorder);

            content.Children.Add(BuildBanner(
                result.BigSuccess.OK
                    ? "大成功判定: 必定大成功"
                    : "大成功判定: " + ExpeditionCheckEvaluator.FormatBigSuccessRate(result.BigSuccess.Rate),
                result.BigSuccess.OK,
                result.BigSuccess.OK ? BannerGoldBrush : BannerNeutralBrush));

            var bigBorder = new Border
            {
                Margin = new Thickness(0, 8, 0, 0),
                Background = SectionBrush,
                CornerRadius = new CornerRadius(6),
                ClipToBounds = true,
                Child = BuildCheckItems(result.BigSuccess.Items),
            };
            content.Children.Add(bigBorder);

            var footer = Text(
                "远征判定参考 KantaiHomo expedition_req.json；第 2~4 舰队分别判定。",
                13, MutedBrush, FontWeights.Normal);
            footer.TextWrapping = TextWrapping.Wrap;
            footer.Margin = new Thickness(0, 12, 0, 0);
            content.Children.Add(footer);

            if (_detailScroll != null && scrollOffset > 0)
                _detailScroll.ScrollToVerticalOffset(scrollOffset);
        }

        FrameworkElement BuildDetailHeader(ExpeditionRequirement req, int deckId)
        {
            var header = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                VerticalAlignment = VerticalAlignment.Center,
            };

            var back = FlatButton("‹ 返回", AccentBrush, 16);
            back.VerticalAlignment = VerticalAlignment.Center;
            back.Margin = new Thickness(0, 0, 6, 0);
            back.Click += delegate { BackToList(); };
            header.Children.Add(back);

            var code = CodeBadge(req.Code);
            code.VerticalAlignment = VerticalAlignment.Center;
            header.Children.Add(code);

            var name = Text(req.DisplayName, 15, MainBrush, FontWeights.Normal);
            name.VerticalAlignment = VerticalAlignment.Center;
            name.Margin = new Thickness(6, 0, 0, 0);
            name.TextTrimming = TextTrimming.CharacterEllipsis;
            header.Children.Add(name);

            var deck = Text("第" + deckId.ToString(CultureInfo.InvariantCulture) + "舰队",
                14, MutedBrush, FontWeights.Normal);
            deck.VerticalAlignment = VerticalAlignment.Center;
            deck.Margin = new Thickness(12, 0, 0, 0);
            header.Children.Add(deck);

            return header;
        }

        FrameworkElement BuildCheckItems(IList<ExpeditionCheckItem> items)
        {
            var panel = new StackPanel();
            for (var i = 0; i < items.Count; i++)
                panel.Children.Add(BuildCheckItemRow(items[i]));
            return panel;
        }

        FrameworkElement BuildCheckItemRow(ExpeditionCheckItem item)
        {
            var row = new Border
            {
                Background = SectionBrush,
                Padding = new Thickness(8, 7, 8, 7),
                BorderBrush = RowBorderBrush,
                BorderThickness = new Thickness(0, 0, 0, 1),
            };
            var grid = new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            row.Child = grid;

            var check = Text(item.OK ? "☑" : "☐", 17,
                item.OK ? CheckOkBrush : CheckFailBrush, FontWeights.Normal);
            check.VerticalAlignment = VerticalAlignment.Top;
            check.Margin = new Thickness(0, 0, 6, 0);
            grid.Children.Add(check);

            FrameworkElement body;
            if (item.Schemes.Count > 0)
            {
                var flow = new WrapPanel();
                var label = Text(item.Label + ": ", 15,
                    item.OK ? MainBrush : FailFgBrush, FontWeights.Normal);
                flow.Children.Add(label);
                for (var i = 0; i < item.Schemes.Count; i++)
                {
                    if (i > 0)
                    {
                        var or = Text("or", 13, MutedBrush, FontWeights.Normal);
                        or.Margin = new Thickness(4, 0, 4, 0);
                        flow.Children.Add(or);
                    }
                    var scheme = item.Schemes[i];
                    var chip = new Border
                    {
                        Background = SchemeBrush,
                        CornerRadius = new CornerRadius(4),
                        Padding = new Thickness(5, 2, 5, 2),
                        Margin = new Thickness(0, 2, 0, 2),
                        Child = Text(scheme.Text, 13,
                            scheme.OK ? CheckOkBrush : CheckFailBrush, FontWeights.Normal),
                    };
                    flow.Children.Add(chip);
                }
                body = flow;
            }
            else
            {
                var label = Text(item.Label, 15,
                    item.OK ? MainBrush : FailFgBrush, FontWeights.Normal);
                label.TextWrapping = TextWrapping.Wrap;
                body = label;
            }

            body.SetValue(Grid.ColumnProperty, 1);
            grid.Children.Add(body);
            return row;
        }

        FrameworkElement BuildBanner(string title, bool ok, Brush background)
        {
            var panel = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                VerticalAlignment = VerticalAlignment.Center,
            };
            var icon = Text(ok ? "☑" : "☐", 17, Brushes.White, FontWeights.Normal);
            icon.Margin = new Thickness(0, 0, 6, 0);
            panel.Children.Add(icon);
            panel.Children.Add(Text(title, 15, Brushes.White, FontWeights.SemiBold));

            return new Border
            {
                Background = background,
                CornerRadius = new CornerRadius(6),
                Padding = new Thickness(8, 6, 8, 6),
                Child = panel,
            };
        }

        static Border CodeBadge(string code)
        {
            return new Border
            {
                Background = CodeBrush,
                CornerRadius = new CornerRadius(4),
                Padding = new Thickness(6, 2, 6, 2),
                MinWidth = 34,
                Child = new TextBlock
                {
                    Text = code ?? string.Empty,
                    FontSize = 13,
                    FontWeight = FontWeights.Bold,
                    Foreground = Brushes.White,
                    TextAlignment = TextAlignment.Center,
                },
            };
        }

        static string StateSignature(ExpeditionState state)
        {
            if (state == null)
                return "null";

            var builder = new StringBuilder();
            foreach (var deckId in CheckDeckIDs)
            {
                var fleet = state.GetFleet(deckId);
                builder.Append(deckId.ToString(CultureInfo.InvariantCulture)).Append('|');
                if (fleet == null)
                {
                    builder.Append("-|");
                    continue;
                }
                builder.Append(fleet.Ships.Count.ToString(CultureInfo.InvariantCulture)).Append('|');
                for (var i = 0; i < fleet.Ships.Count; i++)
                {
                    var ship = fleet.Ships[i];
                    builder.Append(ship.Name.Length.ToString(CultureInfo.InvariantCulture))
                        .Append(':').Append(ship.Name).Append(',')
                        .Append(ship.Type.ToString(CultureInfo.InvariantCulture)).Append(',')
                        .Append(ship.Level.ToString(CultureInfo.InvariantCulture)).Append(',')
                        .Append(ship.Firepower.ToString(CultureInfo.InvariantCulture)).Append(',')
                        .Append(ship.AA.ToString(CultureInfo.InvariantCulture)).Append(',')
                        .Append(ship.ASW.ToString(CultureInfo.InvariantCulture)).Append(',')
                        .Append(ship.LoS.ToString(CultureInfo.InvariantCulture)).Append(',')
                        .Append(ship.Condition.ToString(CultureInfo.InvariantCulture)).Append(',')
                        .Append(ship.NeedsResupply ? "1" : "0").Append(',')
                        .Append(ship.Drums.ToString(CultureInfo.InvariantCulture)).Append(';');
                }
                builder.Append('|');
            }
            return builder.ToString();
        }

        static TextBlock Text(string value, double fontSize, Brush foreground, FontWeight weight)
        {
            return new TextBlock
            {
                Text = value,
                FontSize = fontSize,
                Foreground = foreground,
                FontWeight = weight,
            };
        }

        static Button FlatButton(string text, Brush foreground, double fontSize)
        {
            return new Button
            {
                Content = text,
                FontSize = fontSize,
                Foreground = foreground,
                Background = Brushes.Transparent,
                BorderThickness = new Thickness(0),
                Padding = new Thickness(4, 2, 4, 2),
                Cursor = Cursors.Hand,
            };
        }

        static SolidColorBrush Brush(byte r, byte g, byte b)
        {
            var brush = new SolidColorBrush(Color.FromRgb(r, g, b));
            brush.Freeze();
            return brush;
        }
    }
}
