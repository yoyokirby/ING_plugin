using Sakuno.KanColle.Amatsukaze.Game;
using Sakuno.KanColle.Amatsukaze.Game.Models;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace Sakuno.KanColle.Amatsukaze.Plugin.RoutePrediction
{
    internal sealed class RoutePredictionToolPane : UserControl
    {
        static readonly string[] FallbackAreaNames =
        {
            "鎮守府海域", "南西諸島海域", "北方海域", "西方海域", "南方海域", "中部海域", "南西海域",
        };

        static readonly SolidColorBrush RootBrush = Brush(0x1B, 0x1B, 0x1C);
        static readonly SolidColorBrush HeaderBrush = Brush(0x2D, 0x2D, 0x30);
        static readonly SolidColorBrush SurfaceBrush = Brush(0x2D, 0x2D, 0x30);
        static readonly SolidColorBrush FieldBrush = Brush(0x3F, 0x3F, 0x46);
        static readonly SolidColorBrush ChartBarBrush = Brush(0x2D, 0x2D, 0x30);
        static readonly SolidColorBrush EncounterBrush = Brush(0x25, 0x25, 0x26);
        static readonly SolidColorBrush InkBrush = Brush(0xF1, 0xF1, 0xF1);
        static readonly SolidColorBrush MainBrush = Brush(0xC8, 0xC8, 0xC8);
        static readonly SolidColorBrush MutedBrush = Brush(0x9A, 0x9A, 0x9A);
        static readonly SolidColorBrush AccentBrush = Brush(0x4E, 0xA1, 0xE0);
        static readonly SolidColorBrush AccentBackgroundBrush = Brush(0x00, 0x7A, 0xCC);
        static readonly SolidColorBrush GoldBrush = Brush(0xF2, 0xC9, 0x4C);
        static readonly SolidColorBrush GoldButtonTextBrush = Brush(0x1B, 0x1B, 0x1C);
        static readonly SolidColorBrush AquaBrush = Brush(0x4F, 0xC3, 0xF7);
        static readonly SolidColorBrush UnknownBrush = Brush(0xB3, 0x9D, 0xDB);
        static readonly SolidColorBrush DangerBrush = Brush(0xEB, 0x57, 0x57);
        static readonly SolidColorBrush EnemyBrush = Brush(0xC8, 0xC8, 0xC8);
        static readonly SolidColorBrush MutedGoldBackground = Brush(0x3F, 0x3F, 0x46);
        static readonly SolidColorBrush MutedGoldBackground2 = Brush(0x3F, 0x3F, 0x46);
        static readonly SolidColorBrush SelectedStageBrush = Brush(0x3F, 0x3F, 0x46);
        static readonly SolidColorBrush SelectedMapTextBrush = Brush(0xFF, 0xFF, 0xFF);
        static readonly SolidColorBrush DividerBrush = Brush(0x3F, 0x3F, 0x46);

        readonly DispatcherTimer _timer;
        readonly Dictionary<string, string> _choices =
            new Dictionary<string, string>(StringComparer.Ordinal);

        RouteAtlas _atlas;
        RouteMap _current;
        int _area = 1;
        int _stage = 1;
        bool _loaded;
        bool _suppressUi;

        StackPanel _mapPickerHost;
        ComboBox _areaCombo;
        TextBlock _mapTitleText;
        TextBlock _fleetStatusText;
        TextBlock _fleetShipsText;
        TextBlock _fleetLoScoresText;
        TextBlock _fleetCombinedText;
        TextBlock _fleetWaitingText;
        StackPanel _fleetPanel;
        RouteChartControl _chart;
        WrapPanel _pendingHost;
        Border _pathsBorder;
        StackPanel _pathsHost;
        Border _detailsBorder;
        StackPanel _detailsHost;
        ScrollViewer _detailsScroll;

        RouteFleetSnapshot _snapshot;
        string _fleetSignature = "<unseen>";
        string _areaSignature = string.Empty;

        Prediction _prediction = new Prediction();
        string _selected = string.Empty;
        readonly List<string> _pending = new List<string>();

        internal RoutePredictionToolPane()
        {
            Background = RootBrush;
            Focusable = true;

            _timer = new DispatcherTimer();
            _timer.Interval = TimeSpan.FromSeconds(1);
            _timer.Tick += OnTimerTick;

            Loaded += OnLoaded;
            Unloaded += OnUnloaded;

            InitializePage();
        }

        void InitializePage()
        {
            try
            {
                if (_atlas == null)
                    _atlas = RouteAtlas.Load();
                if (_atlas == null || _atlas.Maps.Count == 0)
                    throw new InvalidOperationException("Route atlas is empty.");

                BuildMainPage();
                RoutePredictionLog.Write("RoutePrediction page initialized with " +
                    _atlas.Maps.Count.ToString(CultureInfo.InvariantCulture) + " normal maps.");
            }
            catch (Exception exception)
            {
                _atlas = null;
                RoutePredictionLog.Write("RoutePrediction page initialization failed: " + exception);
                Content = BuildErrorPage(exception.Message);
            }
        }

        void BuildMainPage()
        {
            _timer.Stop();
            _choices.Clear();
            _prediction = new Prediction();
            _selected = string.Empty;
            _pending.Clear();
            _snapshot = null;
            _fleetSignature = "<unseen>";
            _areaSignature = string.Empty;

            var root = new Grid { Background = RootBrush };
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

            var header = new Border
            {
                Background = HeaderBrush,
                Height = 48,
                Padding = new Thickness(14, 4, 14, 4),
            };
            Grid.SetRow(header, 0);
            root.Children.Add(header);

            var headerGrid = new Grid();
            headerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            headerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            headerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            header.Child = headerGrid;

            var title = Text("航线预测", 17, MainBrush, FontWeights.Bold);
            title.VerticalAlignment = VerticalAlignment.Center;
            headerGrid.Children.Add(title);

            _areaCombo = new ComboBox
            {
                MinWidth = 180,
                Height = 32,
                Margin = new Thickness(10, 0, 0, 0),
                VerticalAlignment = VerticalAlignment.Center,
                Background = FieldBrush,
                Foreground = AccentBrush,
                BorderThickness = new Thickness(0),
            };
            _areaCombo.SelectionChanged += OnAreaSelectionChanged;
            Grid.SetColumn(_areaCombo, 1);
            headerGrid.Children.Add(_areaCombo);

            _mapTitleText = Text(string.Empty, 12, MutedBrush, FontWeights.Normal);
            _mapTitleText.TextTrimming = TextTrimming.CharacterEllipsis;
            _mapTitleText.HorizontalAlignment = HorizontalAlignment.Right;
            _mapTitleText.VerticalAlignment = VerticalAlignment.Center;
            _mapTitleText.Margin = new Thickness(12, 0, 0, 0);
            Grid.SetColumn(_mapTitleText, 2);
            headerGrid.Children.Add(_mapTitleText);

            var body = new Grid
            {
                Margin = new Thickness(12, 10, 12, 0),
            };
            Grid.SetRow(body, 1);
            root.Children.Add(body);
            body.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(6, GridUnitType.Star) });
            body.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(4, GridUnitType.Star) });

            var leftScroll = new ScrollViewer
            {
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
                Padding = new Thickness(0, 0, 4, 0),
            };
            Grid.SetColumn(leftScroll, 0);
            body.Children.Add(leftScroll);

            var left = new StackPanel
            {
                Margin = new Thickness(0, 0, 8, 20),
            };
            leftScroll.Content = left;

            _mapPickerHost = new StackPanel();
            left.Children.Add(_mapPickerHost);

            _fleetPanel = new StackPanel
            {
                Margin = new Thickness(0, 0, 0, 8),
            };
            var fleetBorder = new Border
            {
                Background = SurfaceBrush,
                CornerRadius = new CornerRadius(2),
                Padding = new Thickness(12, 5, 12, 10),
                Child = _fleetPanel,
            };
            left.Children.Add(fleetBorder);

            var fleetHeader = new Grid();
            fleetHeader.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            fleetHeader.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            fleetHeader.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            _fleetPanel.Children.Add(fleetHeader);

            var fleetTitle = Text("第一舰队", 14, MainBrush, FontWeights.Bold);
            fleetTitle.VerticalAlignment = VerticalAlignment.Center;
            fleetHeader.Children.Add(fleetTitle);

            _fleetStatusText = Text(string.Empty, 12, AccentBrush, FontWeights.Normal);
            _fleetStatusText.VerticalAlignment = VerticalAlignment.Center;
            _fleetStatusText.Margin = new Thickness(8, 0, 0, 0);
            Grid.SetColumn(_fleetStatusText, 1);
            fleetHeader.Children.Add(_fleetStatusText);

            var refresh = FlatButton("刷新", AccentBrush, 13);
            refresh.Click += OnRefreshClick;
            refresh.VerticalAlignment = VerticalAlignment.Center;
            Grid.SetColumn(refresh, 2);
            fleetHeader.Children.Add(refresh);

            _fleetShipsText = Text(string.Empty, 13, MainBrush, FontWeights.Normal);
            _fleetShipsText.TextWrapping = TextWrapping.Wrap;
            _fleetShipsText.LineHeight = 19;
            _fleetShipsText.Margin = new Thickness(0, 5, 0, 0);
            _fleetPanel.Children.Add(_fleetShipsText);

            _fleetLoScoresText = Text(string.Empty, 12, MutedBrush, FontWeights.Normal);
            _fleetLoScoresText.TextWrapping = TextWrapping.Wrap;
            _fleetLoScoresText.LineHeight = 17;
            _fleetLoScoresText.Margin = new Thickness(0, 5, 0, 0);
            _fleetPanel.Children.Add(_fleetLoScoresText);

            _fleetCombinedText = Text("当前为联合舰队，仅按第一舰队单独出击推演。", 12, GoldBrush, FontWeights.Normal);
            _fleetCombinedText.TextWrapping = TextWrapping.Wrap;
            _fleetCombinedText.Margin = new Thickness(0, 5, 0, 0);
            _fleetCombinedText.Visibility = Visibility.Collapsed;
            _fleetPanel.Children.Add(_fleetCombinedText);

            _fleetWaitingText = Text("等待第一舰队及装备数据。进入母港后可查看预测，当前可查各点敌舰。", 13, MutedBrush, FontWeights.Normal);
            _fleetWaitingText.TextWrapping = TextWrapping.Wrap;
            _fleetWaitingText.LineHeight = 19;
            _fleetWaitingText.Margin = new Thickness(0, 5, 0, 0);
            _fleetPanel.Children.Add(_fleetWaitingText);

            var chartBorder = new Border
            {
                Background = ChartBarBrush,
                CornerRadius = new CornerRadius(2),
                Margin = new Thickness(0, 0, 0, 8),
                ClipToBounds = true,
                Child = BuildChartPanel(),
            };
            left.Children.Add(chartBorder);

            _pendingHost = new WrapPanel
            {
                Visibility = Visibility.Collapsed,
                Margin = new Thickness(0, 0, 0, 6),
            };
            left.Children.Add(_pendingHost);

            var hint = Text("点选节点查看详情。边上数字为从起点持续进击、经过该边的概率。", 12, MutedBrush, FontWeights.Normal);
            hint.TextWrapping = TextWrapping.Wrap;
            hint.LineHeight = 18;
            hint.Margin = new Thickness(0, 0, 0, 8);
            left.Children.Add(hint);

            _pathsHost = new StackPanel();
            _pathsBorder = new Border
            {
                Background = SurfaceBrush,
                CornerRadius = new CornerRadius(2),
                Padding = new Thickness(12),
                Child = _pathsHost,
                Visibility = Visibility.Collapsed,
            };
            left.Children.Add(_pathsBorder);

            _detailsScroll = new ScrollViewer
            {
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
                Padding = new Thickness(4, 0, 0, 0),
            };
            Grid.SetColumn(_detailsScroll, 1);
            body.Children.Add(_detailsScroll);

            _detailsHost = new StackPanel
            {
                Margin = new Thickness(0, 0, 0, 20),
            };
            _detailsBorder = new Border
            {
                Background = SurfaceBrush,
                CornerRadius = new CornerRadius(2),
                Padding = new Thickness(12),
                Child = _detailsHost,
            };
            _detailsScroll.Content = _detailsBorder;

            _area = 1;
            _current = _atlas.Maps[0];
            _stage = DefaultStage(_current);
            UpdateAreaComboNames();
            UpdateAreaSelection();
            BuildMapPicker();
            UpdateMapTitle();

            Content = root;
            if (_loaded)
                _timer.Start();

            Recalculate(string.Empty);
            RefreshFleet(true);
        }

        FrameworkElement BuildChartPanel()
        {
            var panel = new StackPanel();
            _chart = new RouteChartControl
            {
                HorizontalAlignment = HorizontalAlignment.Stretch,
                Margin = new Thickness(0),
            };
            _chart.NodeSelected += OnChartNodeSelected;
            panel.Children.Add(_chart);

            var legend = new Grid
            {
                Height = 34,
                Background = ChartBarBrush,
                Margin = new Thickness(0),
            };
            legend.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            legend.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            panel.Children.Add(legend);

            var leftLegend = new WrapPanel
            {
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(10, 0, 0, 0),
            };
            Grid.SetColumn(leftLegend, 0);
            legend.Children.Add(leftLegend);

            leftLegend.Children.Add(LegendText("→ 必经", AquaBrush));
            leftLegend.Children.Add(LegendText("◇ 可选", GoldBrush));
            var bossIcon = RouteNodeIconCache.Get("icons/node/boss.png");
            if (bossIcon != null)
            {
                var image = new Image
                {
                    Source = bossIcon,
                    Width = 14,
                    Height = 14,
                    Stretch = Stretch.Uniform,
                    VerticalAlignment = VerticalAlignment.Center,
                    Margin = new Thickness(0, 0, 3, 0),
                };
                leftLegend.Children.Add(image);
            }
            leftLegend.Children.Add(LegendText("首领", DangerBrush, false));

            leftLegend.Children.Add(LegendText("? 未知", UnknownBrush));
            var schematic = Text("示意图", 11, MutedBrush, FontWeights.Normal);
            schematic.VerticalAlignment = VerticalAlignment.Center;
            schematic.Margin = new Thickness(0, 0, 10, 0);
            Grid.SetColumn(schematic, 1);
            legend.Children.Add(schematic);

            return panel;
        }

        static TextBlock LegendText(string text, Brush foreground)
        {
            return LegendText(text, foreground, true);
        }

        static TextBlock LegendText(string text, Brush foreground, bool margin)
        {
            var block = Text(text, 11, foreground, FontWeights.Normal);
            block.VerticalAlignment = VerticalAlignment.Center;
            if (margin)
                block.Margin = new Thickness(0, 0, 10, 0);
            return block;
        }

        FrameworkElement BuildErrorPage(string message)
        {
            var errorPanel = new StackPanel
            {
                VerticalAlignment = VerticalAlignment.Center,
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(24),
            };
            errorPanel.Children.Add(Text("航线数据读取失败", 16, DangerBrush, FontWeights.Bold));
            errorPanel.Children.Add(Text(message ?? string.Empty, 12, MutedBrush, FontWeights.Normal));
            var retry = FlatButton("重试", AccentBrush, 14);
            retry.Margin = new Thickness(0, 14, 0, 0);
            retry.Click += OnRetryClick;
            errorPanel.Children.Add(retry);

            return new Grid
            {
                Background = RootBrush,
                Children = { errorPanel },
            };
        }

        void OnRetryClick(object sender, RoutedEventArgs e)
        {
            InitializePage();
        }

        void OnLoaded(object sender, RoutedEventArgs e)
        {
            _loaded = true;
            if (_atlas != null)
            {
                _timer.Start();
                RefreshFleet(true);
            }
        }

        void OnUnloaded(object sender, RoutedEventArgs e)
        {
            _loaded = false;
            _timer.Stop();
        }

        void OnTimerTick(object sender, EventArgs e)
        {
            if (_loaded)
            {
                RefreshAreaNames();
                UpdateMapTitle();
                RefreshFleet(false);
            }
        }

        void OnRefreshClick(object sender, RoutedEventArgs e)
        {
            RefreshAreaNames();
            RefreshFleet(true);
        }

        void OnAreaSelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_suppressUi || _atlas == null)
                return;

            var index = _areaCombo.SelectedIndex;
            if (index < 0)
                return;

            var nextArea = index + 1;
            if (nextArea == _area)
                return;

            var prefix = nextArea.ToString(CultureInfo.InvariantCulture) + "-";
            for (var i = 0; i < _atlas.Maps.Count; i++)
            {
                if (_atlas.Maps[i].ID.StartsWith(prefix, StringComparison.Ordinal))
                {
                    OpenMap(_atlas.Maps[i], true);
                    return;
                }
            }
        }

        void OnChartNodeSelected(string id)
        {
            SelectNode(id, true);
        }

        void RefreshAreaNames()
        {
            if (_atlas == null)
                return;

            var names = new string[7];
            for (var area = 1; area <= 7; area++)
                names[area - 1] = area.ToString(CultureInfo.InvariantCulture) + " " + GetAreaName(area);

            var signature = string.Join("|", names);
            if (signature == _areaSignature)
                return;

            _areaSignature = signature;
            _suppressUi = true;
            try
            {
                _areaCombo.Items.Clear();
                for (var i = 0; i < names.Length; i++)
                    _areaCombo.Items.Add(names[i]);
                UpdateAreaSelection();
            }
            finally
            {
                _suppressUi = false;
            }
        }

        void UpdateAreaComboNames()
        {
            _areaSignature = string.Empty;
            RefreshAreaNames();
        }

        void UpdateAreaSelection()
        {
            if (_areaCombo == null)
                return;

            _suppressUi = true;
            try
            {
                _areaCombo.SelectedIndex = Math.Max(0, Math.Min(6, _area - 1));
            }
            finally
            {
                _suppressUi = false;
            }
        }

        string GetAreaName(int area)
        {
            try
            {
                var game = KanColleGame.Current;
                if (game != null && game.MasterInfo != null)
                {
                    MapAreaInfo info;
                    if (game.MasterInfo.MapAreas.TryGetValue(area, out info) && info != null)
                    {
                        var translated = info.TranslatedName;
                        if (!string.IsNullOrEmpty(translated))
                            return translated;
                        if (!string.IsNullOrEmpty(info.Name))
                            return info.Name;
                    }
                }
            }
            catch
            {
            }

            if (area >= 1 && area <= FallbackAreaNames.Length)
                return FallbackAreaNames[area - 1];
            return "海域 " + area.ToString(CultureInfo.InvariantCulture);
        }

        string GetMapTitle(RouteMap map)
        {
            if (map == null)
                return string.Empty;

            var title = map.ID;
            try
            {
                var game = KanColleGame.Current;
                if (game != null && game.MasterInfo != null)
                {
                    MapMasterInfo info;
                    if (game.MasterInfo.Maps.TryGetValue(ParseMapID(map.ID), out info) && info != null)
                    {
                        var translated = info.TranslatedName;
                        if (!string.IsNullOrEmpty(translated))
                            title += "  " + translated;
                        else if (!string.IsNullOrEmpty(info.Name))
                            title += "  " + info.Name;
                    }
                }
            }
            catch
            {
            }

            return title;
        }

        void UpdateMapTitle()
        {
            if (_mapTitleText != null)
                _mapTitleText.Text = GetMapTitle(_current);
        }

        void BuildMapPicker()
        {
            if (_current == null || _mapPickerHost == null)
                return;

            _mapPickerHost.Children.Clear();

            var maps = _atlas.Maps.Where(m => m.ID.StartsWith(
                _area.ToString(CultureInfo.InvariantCulture) + "-", StringComparison.Ordinal)).ToList();
            var mapGrid = new UniformGrid
            {
                Columns = Math.Max(1, maps.Count),
                Margin = new Thickness(0, 0, 0, 4),
            };
            _mapPickerHost.Children.Add(mapGrid);

            for (var i = 0; i < maps.Count; i++)
            {
                var map = maps[i];
                var selected = map == _current;
                var button = new Button
                {
                    Content = map.ID,
                    Height = 34,
                    Margin = new Thickness(2, 0, 2, 0),
                    FontSize = 14,
                    FontWeight = selected ? FontWeights.SemiBold : FontWeights.Normal,
                    Foreground = selected ? SelectedMapTextBrush : MutedBrush,
                    Background = selected ? AccentBackgroundBrush : SurfaceBrush,
                    BorderThickness = new Thickness(0),
                    Padding = new Thickness(0),
                    Cursor = Cursors.Hand,
                };
                button.Click += OnMapButtonClick;
                button.Tag = map;
                mapGrid.Children.Add(button);
            }

            if (_current.Breakpoints.Count > 0)
            {
                var stageGrid = new Grid
                {
                    Margin = new Thickness(0, 3, 0, 0),
                };
                stageGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                stageGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                _mapPickerHost.Children.Add(stageGrid);

                var label = Text("开放阶段", 12, MutedBrush, FontWeights.Normal);
                label.VerticalAlignment = VerticalAlignment.Center;
                label.Margin = new Thickness(0, 0, 6, 0);
                stageGrid.Children.Add(label);

                var stageCount = _current.Breakpoints.Count + 1;
                var labels = RouteDisplay.StageLabels(_current.ID, stageCount);
                var stageButtons = new UniformGrid
                {
                    Columns = Math.Max(1, stageCount),
                };
                Grid.SetColumn(stageButtons, 1);
                stageGrid.Children.Add(stageButtons);

                for (var i = 0; i < stageCount; i++)
                {
                    var stage = i + 1;
                    var selected = stage == _stage;
                    var button = new Button
                    {
                        Content = i < labels.Length ? labels[i] : "P" + stage.ToString(CultureInfo.InvariantCulture),
                        Height = 30,
                        Margin = new Thickness(2, 0, 2, 0),
                        FontSize = 13,
                        Foreground = selected ? AccentBrush : MutedBrush,
                        Background = selected ? SelectedStageBrush : SurfaceBrush,
                        BorderThickness = new Thickness(0),
                        Padding = new Thickness(0),
                        Cursor = Cursors.Hand,
                    };
                    button.Click += OnStageButtonClick;
                    button.Tag = stage;
                    stageButtons.Children.Add(button);
                }
            }
        }

        void OnMapButtonClick(object sender, RoutedEventArgs e)
        {
            var button = sender as Button;
            if (button == null)
                return;

            var map = button.Tag as RouteMap;
            if (map != null)
                OpenMap(map, true);
        }

        void OnStageButtonClick(object sender, RoutedEventArgs e)
        {
            var button = sender as Button;
            if (button == null || !(button.Tag is int))
                return;

            SetStage((int)button.Tag);
        }

        void OpenMap(RouteMap map, bool resetStage)
        {
            if (map == null)
                return;

            _current = map;
            _area = ParseArea(map.ID);
            if (resetStage)
                _stage = DefaultStage(map);
            _choices.Clear();
            _selected = string.Empty;

            UpdateAreaSelection();
            BuildMapPicker();
            UpdateMapTitle();
            Recalculate(string.Empty);
        }

        void SetStage(int stage)
        {
            if (_current == null)
                return;

            _stage = stage;
            _choices.Clear();
            BuildMapPicker();
            Recalculate(string.Empty);
        }

        int DefaultStage(RouteMap map)
        {
            if (map == null || map.Breakpoints.Count == 0)
                return 1;

            var cleared = false;
            try
            {
                var game = KanColleGame.Current;
                if (game != null && game.Maps != null)
                {
                    MapInfo info;
                    if (game.Maps.TryGetValue(ParseMapID(map.ID), out info) && info != null)
                        cleared = info.IsCleared;
                }
            }
            catch
            {
            }

            return RouteDisplay.StageFor(map, cleared, 1);
        }

        void Recalculate(string keep)
        {
            if (_current == null)
                return;

            _prediction = RoutePredictor.Predict(_current, _snapshot != null ? _snapshot.Fleet : null, _choices, _stage);
            _chart.Prediction = _prediction;

            _pending.Clear();
            for (var i = 0; i < _prediction.Nodes.Count; i++)
            {
                var node = _prediction.Nodes[i];
                if (node.Type == 91 && !IsZero(node.Probability) && !_choices.ContainsKey(node.ID))
                    _pending.Add(node.ID);
            }

            UpdatePendingPanel();
            UpdatePathsPanel();

            PredictedNode firstFork = null;
            PredictedNode boss = null;
            PredictedNode firstBattle = null;
            for (var i = 0; i < _prediction.Nodes.Count; i++)
            {
                var node = _prediction.Nodes[i];
                if (firstFork == null && !IsZero(node.Probability))
                {
                    var activeEdges = 0;
                    for (var j = 0; j < _prediction.Edges.Count; j++)
                    {
                        var edge = _prediction.Edges[j];
                        if (edge.From == node.ID && !IsZero(edge.Probability))
                            activeEdges++;
                    }
                    if (activeEdges > 1)
                        firstFork = node;
                }
                if (boss == null && node.Type == 5 && !IsZero(node.Probability))
                    boss = node;
                if (firstBattle == null && node.Enemies.Count > 0)
                    firstBattle = node;
            }

            var target = FindPredictedNode(keep);
            if (target == null && _pending.Count > 0)
                target = FindPredictedNode(_pending[0]);
            if (target == null && firstFork != null)
                target = firstFork;
            if (target == null && boss != null)
                target = boss;
            if (target == null && firstBattle != null)
                target = firstBattle;
            if (target == null)
                target = FindPredictedNode("1");
            if (target == null && _prediction.Nodes.Count > 0)
                target = _prediction.Nodes[0];

            SelectNode(target != null ? target.ID : string.Empty, true);
        }

        static bool IsZero(double? probability)
        {
            return probability.HasValue && probability.Value == 0;
        }

        PredictedNode FindPredictedNode(string id)
        {
            if (string.IsNullOrEmpty(id) || _prediction == null)
                return null;

            for (var i = 0; i < _prediction.Nodes.Count; i++)
            {
                if (_prediction.Nodes[i].ID == id)
                    return _prediction.Nodes[i];
            }
            return null;
        }

        void SelectNode(string id, bool scrollTop)
        {
            var node = FindPredictedNode(id);
            _selected = node != null ? id : string.Empty;
            _chart.Selected = _selected;

            if (node == null)
            {
                _detailsHost.Children.Clear();
                return;
            }

            var outgoing = _prediction.Edges.Where(e => e.From == node.ID).ToList();
            BuildDetails(node, outgoing);

            if (scrollTop)
                _detailsScroll.ScrollToTop();
        }

        void UpdatePendingPanel()
        {
            _pendingHost.Children.Clear();
            if (_pending.Count == 0)
            {
                _pendingHost.Visibility = Visibility.Collapsed;
                return;
            }

            _pendingHost.Visibility = Visibility.Visible;
            var label = Text("请选择去向", 13, GoldBrush, FontWeights.Normal);
            label.VerticalAlignment = VerticalAlignment.Center;
            label.Margin = new Thickness(0, 0, 7, 0);
            _pendingHost.Children.Add(label);

            for (var i = 0; i < _pending.Count; i++)
            {
                var id = _pending[i];
                var button = new Button
                {
                    Content = id + " 点",
                    Height = 32,
                    Margin = new Thickness(0, 0, 7, 0),
                    Padding = new Thickness(12, 0, 12, 0),
                    FontSize = 13,
                    Foreground = GoldBrush,
                    Background = MutedGoldBackground,
                    BorderThickness = new Thickness(0),
                    Cursor = Cursors.Hand,
                };
                button.Click += delegate { SelectNode(id, true); };
                _pendingHost.Children.Add(button);
            }
        }

        void UpdatePathsPanel()
        {
            _pathsHost.Children.Clear();
            if (_prediction.Paths.Count == 0)
            {
                _pathsBorder.Visibility = Visibility.Collapsed;
                return;
            }

            _pathsBorder.Visibility = Visibility.Visible;
            var header = new Grid();
            header.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            _pathsHost.Children.Add(header);

            header.Children.Add(Text("预计航线", 15, MainBrush, FontWeights.SemiBold));
            var count = Text(_prediction.Paths.Count.ToString(CultureInfo.InvariantCulture) + " 条",
                12, MutedBrush, FontWeights.Normal);
            count.VerticalAlignment = VerticalAlignment.Center;
            Grid.SetColumn(count, 1);
            header.Children.Add(count);

            for (var i = 0; i < _prediction.Paths.Count; i++)
            {
                var path = _prediction.Paths[i];
                var row = new Button
                {
                    Background = Brushes.Transparent,
                    BorderThickness = new Thickness(0),
                    Padding = new Thickness(0, 6, 0, 6),
                    HorizontalContentAlignment = HorizontalAlignment.Stretch,
                    Cursor = Cursors.Hand,
                };

                var rowGrid = new Grid();
                rowGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                rowGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                var pathText = Text(string.Join(" → ", path.Nodes.ToArray()) + (path.Pending ? "  ·  待选" : string.Empty),
                    13, MainBrush, FontWeights.Normal);
                pathText.TextWrapping = TextWrapping.Wrap;
                pathText.LineHeight = 20;
                rowGrid.Children.Add(pathText);

                var probability = Text(RouteDisplay.Probability(path.Probability), 13,
                    path.Pending ? GoldBrush : AccentBrush, FontWeights.Normal);
                probability.VerticalAlignment = VerticalAlignment.Center;
                probability.Margin = new Thickness(8, 0, 0, 0);
                Grid.SetColumn(probability, 1);
                rowGrid.Children.Add(probability);
                row.Content = rowGrid;

                var last = path.Nodes.Count > 0 ? path.Nodes[path.Nodes.Count - 1] : string.Empty;
                row.Click += delegate { SelectNode(last, true); };
                _pathsHost.Children.Add(row);
            }

            var footer = Text(
                "常规海域社区带路规则估算，假定持续进击。未知表示路线可能成立，概率未确定。",
                12, MutedBrush, FontWeights.Normal);
            footer.TextWrapping = TextWrapping.Wrap;
            footer.LineHeight = 18;
            footer.Margin = new Thickness(0, 8, 0, 0);
            _pathsHost.Children.Add(footer);
        }

        void BuildDetails(PredictedNode node, List<PredictedEdge> outgoing)
        {
            _detailsHost.Children.Clear();
            if (node == null)
                return;

            var header = new Grid();
            header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            header.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            _detailsHost.Children.Add(header);

            var nodes = _prediction.Nodes;
            var selector = new ComboBox
            {
                MinWidth = 90,
                Height = 30,
                Background = FieldBrush,
                Foreground = MainBrush,
                BorderThickness = new Thickness(0),
            };
            for (var i = 0; i < nodes.Count; i++)
                selector.Items.Add(nodes[i].ID + " 点");
            selector.SelectedIndex = -1;
            for (var i = 0; i < nodes.Count; i++)
            {
                if (nodes[i].ID == node.ID)
                {
                    selector.SelectedIndex = i;
                    break;
                }
            }
            selector.SelectionChanged += delegate
            {
                if (_suppressUi)
                    return;
                var index = selector.SelectedIndex;
                if (index >= 0 && index < nodes.Count)
                    SelectNode(nodes[index].ID, true);
            };
            header.Children.Add(selector);

            var typePanel = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                Margin = new Thickness(9, 0, 0, 0),
                VerticalAlignment = VerticalAlignment.Center,
            };
            Grid.SetColumn(typePanel, 1);
            header.Children.Add(typePanel);

            var icon = RouteNodeIconCache.Get(RouteDisplay.NodeIcon(node.Type, node.ID));
            if (icon != null)
            {
                typePanel.Children.Add(new Image
                {
                    Source = icon,
                    Width = 20,
                    Height = 20,
                    Stretch = Stretch.Uniform,
                    Margin = new Thickness(0, 0, 5, 0),
                });
            }
            typePanel.Children.Add(Text(RouteDisplay.NodeType(node.Type), 15, MainBrush, FontWeights.Bold));

            var arrival = string.Empty;
            if (_snapshot != null)
            {
                arrival = IsZero(node.Probability) && _pending.Count > 0
                    ? "选路待定"
                    : "到达 " + RouteDisplay.Probability(node.Probability);
            }
            var arrivalText = Text(arrival, 13, AccentBrush, FontWeights.Normal);
            arrivalText.VerticalAlignment = VerticalAlignment.Center;
            Grid.SetColumn(arrivalText, 3);
            header.Children.Add(arrivalText);

            if (node.Type == 91)
            {
                var manualPanel = new WrapPanel
                {
                    Margin = new Thickness(0, 8, 0, 0),
                };
                _detailsHost.Children.Add(manualPanel);

                for (var i = 0; i < outgoing.Count; i++)
                {
                    var edge = outgoing[i];
                    var active = !IsZero(edge.Probability);
                    var button = new Button
                    {
                        Content = "去 " + edge.To,
                        Height = 34,
                        MinWidth = 80,
                        Margin = new Thickness(0, 0, 8, 0),
                        FontSize = 14,
                        Foreground = active ? GoldButtonTextBrush : GoldBrush,
                        Background = active ? GoldBrush : MutedGoldBackground2,
                        BorderThickness = new Thickness(0),
                        Cursor = Cursors.Hand,
                    };
                    var edgeCopy = edge;
                    button.Click += delegate
                    {
                        _choices[node.ID] = edgeCopy.To;
                        Recalculate(string.Empty);
                    };
                    manualPanel.Children.Add(button);
                }

                var reset = FlatButton("重选", MutedBrush, 13);
                reset.VerticalAlignment = VerticalAlignment.Center;
                reset.Click += delegate
                {
                    _choices.Remove(node.ID);
                    Recalculate(node.ID);
                };
                manualPanel.Children.Add(reset);
            }

            if (node.Reasons.Count > 0)
            {
                var reasons = Text(string.Join("。", node.Reasons.ToArray()), 13, MutedBrush, FontWeights.Normal);
                reasons.TextWrapping = TextWrapping.Wrap;
                reasons.LineHeight = 19;
                reasons.Margin = new Thickness(0, 8, 0, 0);
                _detailsHost.Children.Add(reasons);
            }

            if (node.Type != 91 && !IsZero(node.Probability) && outgoing.Count > 1)
            {
                var branches = new StackPanel
                {
                    Margin = new Thickness(0, 7, 0, 0),
                };
                _detailsHost.Children.Add(branches);

                for (var i = 0; i < outgoing.Count; i++)
                {
                    var edge = outgoing[i];
                    double? branchProbability = null;
                    if (edge.Probability.HasValue && node.Probability.HasValue &&
                        node.Probability.Value != 0)
                    {
                        branchProbability = edge.Probability.Value / node.Probability.Value;
                    }

                    var row = new Grid
                    {
                        Margin = new Thickness(0, 1, 0, 1),
                    };
                    row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                    row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                    row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                    row.Children.Add(Text(edge.From + " → " + edge.To, 13, MainBrush, FontWeights.Normal));
                    var branchText = Text("分歧 " + RouteDisplay.Probability(branchProbability), 12, MutedBrush, FontWeights.Normal);
                    branchText.VerticalAlignment = VerticalAlignment.Center;
                    Grid.SetColumn(branchText, 1);
                    row.Children.Add(branchText);
                    var cumulativeText = Text("累计 " + RouteDisplay.Probability(edge.Probability), 13, AccentBrush, FontWeights.Normal);
                    cumulativeText.VerticalAlignment = VerticalAlignment.Center;
                    Grid.SetColumn(cumulativeText, 2);
                    row.Children.Add(cumulativeText);
                    branches.Children.Add(row);
                }
            }

            var divider = new Border
            {
                Height = 1,
                Background = DividerBrush,
                Margin = new Thickness(0, 12, 0, 10),
            };
            _detailsHost.Children.Add(divider);

            var encounters = 0;
            for (var i = 0; i < node.Enemies.Count; i++)
                encounters += node.Enemies[i].Count;

            var enemyHeader = new Grid();
            enemyHeader.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            enemyHeader.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            _detailsHost.Children.Add(enemyHeader);
            enemyHeader.Children.Add(Text("敌方编成", 15, MainBrush, FontWeights.SemiBold));
            if (encounters > 0)
            {
                var summary = Text(node.Enemies.Count.ToString(CultureInfo.InvariantCulture) + " 种  ·  " +
                    encounters.ToString(CultureInfo.InvariantCulture) + " 次", 12,
                    encounters < 30 ? GoldBrush : MutedBrush, FontWeights.Normal);
                summary.VerticalAlignment = VerticalAlignment.Center;
                Grid.SetColumn(summary, 1);
                enemyHeader.Children.Add(summary);
            }

            if (encounters > 0)
            {
                var range = string.IsNullOrEmpty(node.Range) ? _atlas.Start + " – " + _atlas.End : node.Range;
                var source = Text("KCNav / TsunDB   " + range +
                    "\n全司令部等级、来路及阶段合计" + (encounters < 30 ? "，样本较少" : string.Empty),
                    11, MutedBrush, FontWeights.Normal);
                source.TextWrapping = TextWrapping.Wrap;
                source.LineHeight = 17;
                source.Margin = new Thickness(0, 4, 0, 7);
                _detailsHost.Children.Add(source);

                for (var i = 0; i < node.Enemies.Count; i++)
                {
                    var encounter = node.Enemies[i];
                    var card = new StackPanel();
                    var enemyCard = new Border
                    {
                        Background = EncounterBrush,
                        CornerRadius = new CornerRadius(2),
                        Padding = new Thickness(10),
                        Margin = new Thickness(0, 0, 0, 6),
                        Child = card,
                    };
                    _detailsHost.Children.Add(enemyCard);

                    var row = new Grid();
                    row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                    row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                    card.Children.Add(row);
                    row.Children.Add(Text(RouteDisplay.Formation(encounter.Formation), 13, MainBrush, FontWeights.SemiBold));
                    var count = Text(encounter.Count.ToString(CultureInfo.InvariantCulture) + " 次  ·  " +
                        RouteDisplay.Probability((double)encounter.Count / encounters), 12,
                        AccentBrush, FontWeights.Normal);
                    count.VerticalAlignment = VerticalAlignment.Center;
                    Grid.SetColumn(count, 1);
                    row.Children.Add(count);

                    var mainText = Text(RouteDisplay.FleetNames(encounter.Main, _atlas.Names), 13, EnemyBrush, FontWeights.Normal);
                    mainText.TextWrapping = TextWrapping.Wrap;
                    mainText.LineHeight = 20;
                    mainText.Margin = new Thickness(0, 4, 0, 0);
                    card.Children.Add(mainText);

                    if (encounter.Escort.Count > 0)
                    {
                        var escortText = Text("护卫  " + RouteDisplay.FleetNames(encounter.Escort, _atlas.Names),
                            13, EnemyBrush, FontWeights.Normal);
                        escortText.TextWrapping = TextWrapping.Wrap;
                        escortText.LineHeight = 20;
                        escortText.Margin = new Thickness(0, 2, 0, 0);
                        card.Children.Add(escortText);
                    }
                }
            }
            else
            {
                var empty = node.Type == 4 || node.Type == 5 || node.Type == 7 || node.Type == 10 ||
                    node.Type == 11 || node.Type == 13 || node.Type == 15 || node.Type == -1
                    ? "当前统计窗口没有记录。"
                    : "此处没有战斗。";
                var message = Text(empty, 13, MutedBrush, FontWeights.Normal);
                message.Margin = new Thickness(0, 6, 0, 0);
                _detailsHost.Children.Add(message);
            }
        }

        void RefreshFleet(bool force)
        {
            if (_atlas == null)
                return;

            var snapshot = RouteFleetSnapshotBuilder.Build();
            var signature = SnapshotSignature(snapshot);
            if (!force && signature == _fleetSignature)
                return;

            _fleetSignature = signature;
            _snapshot = snapshot;
            UpdateFleetInfo();

            if (_current != null)
                Recalculate(_selected);
        }

        void UpdateFleetInfo()
        {
            if (_snapshot == null || _snapshot.Fleet == null)
            {
                _fleetStatusText.Text = string.Empty;
                _fleetShipsText.Visibility = Visibility.Collapsed;
                _fleetLoScoresText.Visibility = Visibility.Collapsed;
                _fleetCombinedText.Visibility = Visibility.Collapsed;
                _fleetWaitingText.Visibility = Visibility.Visible;
                return;
            }

            var fleet = _snapshot.Fleet;
            _fleetWaitingText.Visibility = Visibility.Collapsed;
            _fleetShipsText.Visibility = Visibility.Visible;
            _fleetLoScoresText.Visibility = Visibility.Visible;

            var speed = fleet.Fastest ? "最速" : fleet.Plus ? "高速+" : fleet.Fast ? "高速" : "低速";
            _fleetStatusText.Text = speed + "  ·  电探 " + fleet.Radar.ToString(CultureInfo.InvariantCulture) + " 艘";

            var names = new string[fleet.Ships.Count];
            for (var i = 0; i < fleet.Ships.Count; i++)
            {
                var ship = fleet.Ships[i];
                names[i] = ship != null ? ship.Name : string.Empty;
            }
            _fleetShipsText.Text = string.Join("  ·  ", names);

            var scores = new StringBuilder();
            scores.Append("索敌  ");
            for (var i = 0; i < fleet.Scores.Length; i++)
            {
                if (i > 0)
                    scores.Append("   ");
                scores.Append("×").Append((i + 1).ToString(CultureInfo.InvariantCulture))
                    .Append(" ").Append(fleet.Scores[i].ToString("0.00", CultureInfo.InvariantCulture));
            }
            _fleetLoScoresText.Text = scores.ToString();
            _fleetCombinedText.Visibility = _snapshot.Combined ? Visibility.Visible : Visibility.Collapsed;
        }

        static string SnapshotSignature(RouteFleetSnapshot snapshot)
        {
            if (snapshot == null || snapshot.Fleet == null)
                return "null";

            var fleet = snapshot.Fleet;
            var builder = new StringBuilder();
            builder.Append(snapshot.Combined ? "1" : "0").Append('|')
                .Append(fleet.Size.ToString(CultureInfo.InvariantCulture)).Append('|')
                .Append(fleet.Speed.ToString(CultureInfo.InvariantCulture)).Append('|')
                .Append(fleet.Radar.ToString(CultureInfo.InvariantCulture)).Append('|')
                .Append(fleet.Drums.ToString(CultureInfo.InvariantCulture)).Append('|')
                .Append(fleet.Landing.ToString(CultureInfo.InvariantCulture)).Append('|');

            for (var i = 0; i < fleet.Scores.Length; i++)
            {
                builder.Append(fleet.Scores[i].ToString("R", CultureInfo.InvariantCulture)).Append(',')
                    .Append(fleet.Adjusted[i].ToString("R", CultureInfo.InvariantCulture)).Append(';');
            }
            builder.Append('|');

            for (var i = 0; i < fleet.Ships.Count; i++)
            {
                var ship = fleet.Ships[i];
                if (ship == null)
                {
                    builder.Append("-;");
                    continue;
                }
                builder.Append(ship.Name != null ? ship.Name.Length.ToString(CultureInfo.InvariantCulture) : "0")
                    .Append(':').Append(ship.Name ?? string.Empty).Append(',')
                    .Append(ship.Type.ToString(CultureInfo.InvariantCulture)).Append(',')
                    .Append(ship.Speed.ToString(CultureInfo.InvariantCulture)).Append('[');
                for (var j = 0; j < ship.Equipment.Count; j++)
                {
                    var equipment = ship.Equipment[j];
                    builder.Append(equipment.ID.ToString(CultureInfo.InvariantCulture)).Append(':')
                        .Append(equipment.Type.ToString(CultureInfo.InvariantCulture)).Append(',');
                }
                builder.Append("];");
            }

            return builder.ToString();
        }

        static int ParseArea(string mapID)
        {
            if (string.IsNullOrEmpty(mapID))
                return 1;
            var dash = mapID.IndexOf('-');
            int value;
            if (dash > 0 && int.TryParse(mapID.Substring(0, dash), NumberStyles.None,
                CultureInfo.InvariantCulture, out value))
            {
                return Math.Max(1, Math.Min(7, value));
            }
            return 1;
        }

        static int ParseMapID(string mapID)
        {
            var area = ParseArea(mapID);
            var dash = mapID != null ? mapID.IndexOf('-') : -1;
            var sub = 1;
            if (dash >= 0)
            {
                int value;
                if (int.TryParse(mapID.Substring(dash + 1), NumberStyles.None,
                    CultureInfo.InvariantCulture, out value))
                {
                    sub = value;
                }
            }
            return area * 10 + sub;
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
