using System;
using System.Collections.Generic;
using System.Globalization;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace Sakuno.KanColle.Amatsukaze.Plugin.UseItemCheck
{
    internal sealed class UseItemCheckToolPane : UserControl
    {
        const double TileSize = 75.0;
        const double TileMargin = 2.5;

        static readonly Brush BadgeBackground = CreateBrush(Color.FromArgb(204, 0, 0, 0));
        static readonly Brush StarBackground = CreateBrush(Color.FromArgb(170, 0, 0, 0));
        static readonly Brush PickedStarBrush = CreateBrush(Color.FromRgb(255, 216, 107));
        static readonly Brush UnpickedStarBrush = CreateBrush(Color.FromRgb(235, 235, 235));
        static readonly Brush WarningBrush = CreateBrush(Color.FromRgb(255, 180, 90));

        readonly DispatcherTimer _timer;
        readonly DispatcherTimer _smoothScrollTimer;
        readonly bool _testMode;
        readonly IList<UseItemEntry> _testItems;
        readonly UseItemPickupList _pickup;

        string _signature = "<unseen>";
        bool _loaded;
        ScrollViewer _scroll;
        StackPanel _sectionsHost;
        double _scrollTarget;

        internal UseItemCheckToolPane()
            : this(null, false)
        {
        }

        internal UseItemCheckToolPane(IList<UseItemEntry> testItems)
            : this(testItems, true)
        {
        }

        internal UseItemPickupList Pickup
        {
            get { return _pickup; }
        }

        UseItemCheckToolPane(IList<UseItemEntry> testItems, bool testMode)
        {
            _testMode = testMode;
            _testItems = testItems;
            _pickup = new UseItemPickupList(!testMode);

            Background = Brushes.Transparent;
            Focusable = true;

            _timer = new DispatcherTimer();
            _timer.Interval = TimeSpan.FromSeconds(1);
            _timer.Tick += OnTimerTick;

            _smoothScrollTimer = new DispatcherTimer(DispatcherPriority.Input);
            _smoothScrollTimer.Interval = TimeSpan.FromMilliseconds(16);
            _smoothScrollTimer.Tick += OnSmoothScrollTick;

            Loaded += OnLoaded;
            Unloaded += OnUnloaded;

            BuildPage();

            if (_testMode)
                UpdateItems(_testItems, true);
            else
                RefreshFromGame(true);
        }

        void BuildPage()
        {
            var root = new Grid();
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

            var header = new StackPanel
            {
                Margin = new Thickness(14, 12, 14, 8),
            };
            header.Children.Add(new TextBlock
            {
                Text = "道具一览",
                FontSize = 18,
                FontWeight = FontWeights.Bold,
                Margin = new Thickness(0, 0, 0, 2),
            });
            header.Children.Add(MutedText(
                "点击道具右上角 ☆ 可置顶到 Pick up（★ 再点取消）；数字为当前持有数量，悬停可查看名称与 ID。",
                new Thickness(0, 0, 0, 0)));
            Grid.SetRow(header, 0);
            root.Children.Add(header);

            _scroll = new ScrollViewer
            {
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
                CanContentScroll = false,
                PanningMode = PanningMode.VerticalOnly,
                Margin = new Thickness(14, 0, 14, 12),
            };
            _scroll.PreviewMouseWheel += OnPreviewMouseWheel;
            Grid.SetRow(_scroll, 1);
            root.Children.Add(_scroll);

            _sectionsHost = new StackPanel();
            _scroll.Content = _sectionsHost;

            Content = root;
            if (_loaded && !_testMode)
                _timer.Start();
        }

        void OnLoaded(object sender, RoutedEventArgs e)
        {
            _loaded = true;
            if (!_testMode)
            {
                _timer.Start();
                // Rebuild once after Loaded so the inherited theme resources
                // and the actual available width are applied.
                RefreshFromGame(true);
            }
        }

        void OnUnloaded(object sender, RoutedEventArgs e)
        {
            _loaded = false;
            _timer.Stop();
            _smoothScrollTimer.Stop();
        }

        void OnTimerTick(object sender, EventArgs e)
        {
            if (_loaded && !_testMode)
                RefreshFromGame(false);
        }

        void RefreshFromGame(bool force)
        {
            try
            {
                UpdateItems(UseItemCatalog.BuildForGame(), force);
            }
            catch (Exception exception)
            {
                UseItemCheckLog.WriteOnce("useitem-refresh", "Refreshing useitem layout failed: " + exception);
            }
        }

        void UpdateItems(IList<UseItemEntry> entries, bool force)
        {
            if (_sectionsHost == null)
                return;
            if (entries == null)
                entries = new List<UseItemEntry>();

            var layout = UseItemLayout.Load();
            var signature = UseItemCatalog.Signature(entries) + "\u001D" +
                layout.GetSignature() + "\u001D" + UseItemPickupList.Serialize(_pickup.IDs);
            if (!force && string.Equals(signature, _signature, StringComparison.Ordinal))
                return;

            StopSmoothScroll();
            var offset = _scroll != null ? _scroll.VerticalOffset : 0;
            _signature = signature;

            var byId = new Dictionary<int, UseItemEntry>();
            for (var i = 0; i < entries.Count; i++)
            {
                var entry = entries[i];
                if (entry != null && entry.ID > 0)
                    byId[entry.ID] = entry;
            }

            var placed = new HashSet<int>();
            _sectionsHost.Children.Clear();

            if (!string.IsNullOrEmpty(layout.Warning))
            {
                _sectionsHost.Children.Add(new TextBlock
                {
                    Text = layout.Warning,
                    TextWrapping = TextWrapping.Wrap,
                    Foreground = WarningBrush,
                    Margin = new Thickness(0, 0, 0, 8),
                });
            }

            AddPickupSection(byId);
            AddGridSection("通常", layout.StandardRows, byId, placed);
            AddGridSection("扩张", layout.ExpandedRows, byId, placed);
            AddLimitedSection(layout.LimitedIDs, layout.LimitedColumns, byId, placed);
            AddUnclassifiedSection(entries, placed, byId);

            if (_scroll != null && offset > 0)
                _scroll.ScrollToVerticalOffset(offset);
        }

        void AddPickupSection(IDictionary<int, UseItemEntry> byId)
        {
            var card = AddSection("Pick up", null);
            var wrap = new WrapPanel
            {
                Orientation = Orientation.Horizontal,
            };

            if (_pickup.IDs.Count == 0)
            {
                card.Children.Add(MutedText("点道具格右上角的 ☆ 置顶到这里。", new Thickness(0, 0, 0, 2)));
                return;
            }

            for (var i = 0; i < _pickup.IDs.Count; i++)
            {
                var id = _pickup.IDs[i];
                if (!UseItemCatalog.IsDisplayedID(id))
                    continue;
                wrap.Children.Add(BuildTile(GetEntry(byId, id), true));
            }
            card.Children.Add(wrap);
        }

        void AddGridSection(
            string title,
            int[][] rows,
            IDictionary<int, UseItemEntry> byId,
            ISet<int> placed)
        {
            if (rows == null || rows.Length == 0)
                return;

            var columns = 0;
            for (var r = 0; r < rows.Length; r++)
            {
                if (rows[r] != null && rows[r].Length > columns)
                    columns = rows[r].Length;
            }
            if (columns == 0)
                return;

            var grid = new UniformGrid
            {
                Columns = columns,
                Rows = rows.Length,
            };
            for (var r = 0; r < rows.Length; r++)
            {
                var row = rows[r];
                for (var c = 0; c < columns; c++)
                {
                    var id = row != null && c < row.Length ? row[c] : 0;
                    if (id <= 0 || !UseItemCatalog.IsDisplayedID(id))
                    {
                        grid.Children.Add(BuildEmptySlot());
                        continue;
                    }

                    placed.Add(id);
                    grid.Children.Add(BuildTile(GetEntry(byId, id), _pickup.Contains(id)));
                }
            }

            var card = AddSection(title, null);
            card.Children.Add(BuildScaledGrid(grid));
        }

        void AddLimitedSection(
            int[] ids,
            int columns,
            IDictionary<int, UseItemEntry> byId,
            ISet<int> placed)
        {
            if (ids == null || ids.Length == 0 || columns <= 0)
                return;

            var grid = new UniformGrid
            {
                Columns = columns,
            };
            for (var i = 0; i < ids.Length; i++)
            {
                var id = ids[i];
                if (id <= 0 || !UseItemCatalog.IsDisplayedID(id))
                    continue;
                placed.Add(id);
                grid.Children.Add(BuildTile(GetEntry(byId, id), _pickup.Contains(id)));
            }

            var card = AddSection("期间限定", null);
            card.Children.Add(BuildScaledGrid(grid));
        }

        void AddUnclassifiedSection(
            IList<UseItemEntry> entries,
            ISet<int> placed,
            IDictionary<int, UseItemEntry> byId)
        {
            var extra = new List<UseItemEntry>();
            for (var i = 0; i < entries.Count; i++)
            {
                var entry = entries[i];
                if (entry == null || entry.ID <= 0 || entry.Count <= 0)
                    continue;
                if (!UseItemCatalog.IsDisplayedID(entry.ID) || placed.Contains(entry.ID))
                    continue;
                extra.Add(entry);
            }
            extra.Sort(delegate(UseItemEntry left, UseItemEntry right) { return left.ID.CompareTo(right.ID); });
            if (extra.Count == 0)
                return;

            var card = AddSection(
                "其他持有",
                "未在 item_positions.json 中配置位置、但当前持有的道具。也可以点右上角 ☆ 置顶。");
            var wrap = new WrapPanel
            {
                Orientation = Orientation.Horizontal,
            };
            for (var i = 0; i < extra.Count; i++)
                wrap.Children.Add(BuildTile(GetEntry(byId, extra[i].ID), _pickup.Contains(extra[i].ID)));
            card.Children.Add(wrap);
        }

        Viewbox BuildScaledGrid(UniformGrid grid)
        {
            return new Viewbox
            {
                Stretch = Stretch.Uniform,
                StretchDirection = StretchDirection.DownOnly,
                HorizontalAlignment = HorizontalAlignment.Left,
                Child = grid,
            };
        }

        StackPanel AddSection(string title, string description)
        {
            var content = new StackPanel();
            content.Children.Add(new TextBlock
            {
                Text = title,
                FontSize = 16,
                FontWeight = FontWeights.Bold,
                Margin = new Thickness(0, 0, 0, 6),
            });
            if (!string.IsNullOrEmpty(description))
                content.Children.Add(MutedText(description, new Thickness(0, 0, 0, 8)));

            var card = new Border
            {
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(4),
                Margin = new Thickness(0, 0, 0, 10),
                Padding = new Thickness(12),
                Child = content,
            };
            card.SetResourceReference(Border.BackgroundProperty, "BackgroundBrushKey");
            card.SetResourceReference(Border.BorderBrushProperty, "BorderBrushKey");
            _sectionsHost.Children.Add(card);
            return content;
        }

        FrameworkElement BuildTile(UseItemEntry entry, bool picked)
        {
            var name = GetDisplayName(entry);
            var frame = new Grid
            {
                Width = TileSize,
                Height = TileSize,
                Margin = new Thickness(TileMargin),
                Tag = entry,
                ToolTip = name + "\nID " + entry.ID.ToString(CultureInfo.InvariantCulture) +
                    " · 数量 " + entry.Count.ToString("N0", CultureInfo.InvariantCulture),
            };
            AutomationProperties.SetName(frame, name + "，数量 " + entry.Count.ToString(CultureInfo.InvariantCulture));

            var background = new Border
            {
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(4),
                Background = Brushes.Transparent,
            };
            background.SetResourceReference(Border.BorderBrushProperty, "BorderBrushKey");
            frame.Children.Add(background);

            var icon = UseItemIconLibrary.GetIcon(entry.ID);
            if (icon != null)
            {
                var image = new Image
                {
                    Source = icon,
                    Stretch = Stretch.Uniform,
                    Margin = new Thickness(3),
                };
                RenderOptions.SetBitmapScalingMode(image, BitmapScalingMode.HighQuality);
                frame.Children.Add(image);
            }
            else
            {
                frame.Children.Add(new TextBlock
                {
                    Text = "ID\n" + entry.ID.ToString(CultureInfo.InvariantCulture),
                    TextAlignment = TextAlignment.Center,
                    TextWrapping = TextWrapping.Wrap,
                    FontSize = 12,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center,
                });
            }

            var countText = new TextBlock
            {
                Text = entry.Count.ToString(CultureInfo.InvariantCulture),
                FontSize = 15,
                FontWeight = FontWeights.SemiBold,
                Foreground = Brushes.White,
            };
            var badge = new Border
            {
                Background = BadgeBackground,
                CornerRadius = new CornerRadius(3),
                Padding = new Thickness(4, 0, 4, 0),
                Child = countText,
                HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Bottom,
                Margin = new Thickness(0, 0, 2, 2),
            };
            frame.Children.Add(badge);

            var star = new Button
            {
                Content = new TextBlock
                {
                    Text = picked ? "★" : "☆",
                    FontSize = 16,
                    Foreground = picked ? PickedStarBrush : UnpickedStarBrush,
                },
                Tag = entry.ID,
                Background = StarBackground,
                BorderThickness = new Thickness(0),
                Padding = new Thickness(0),
                Width = 22,
                Height = 22,
                HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Top,
                Margin = new Thickness(0, 2, 2, 0),
                ToolTip = picked ? "从 Pick up 移除" : "加入 Pick up",
            };
            AutomationProperties.SetName(star, (picked ? "从 Pick up 移除 " : "加入 Pick up ") + name);
            star.Click += OnPickupToggle;
            frame.Children.Add(star);

            return frame;
        }

        static Border BuildEmptySlot()
        {
            var slot = new Border
            {
                Width = TileSize,
                Height = TileSize,
                Margin = new Thickness(TileMargin),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(4),
                Background = Brushes.Transparent,
                Opacity = 0.55,
            };
            slot.SetResourceReference(Border.BorderBrushProperty, "BorderBrushKey");
            return slot;
        }

        void OnPickupToggle(object sender, RoutedEventArgs e)
        {
            var button = sender as Button;
            if (button == null)
                return;
            if (!(button.Tag is int))
                return;

            var id = (int)button.Tag;
            if (id <= 0)
                return;

            _pickup.Toggle(id);
            if (_testMode)
                UpdateItems(_testItems, true);
            else
                RefreshFromGame(true);
        }

        static UseItemEntry GetEntry(IDictionary<int, UseItemEntry> byId, int id)
        {
            UseItemEntry entry;
            if (byId.TryGetValue(id, out entry))
                return entry;

            return new UseItemEntry
            {
                ID = id,
                Name = "ID " + id.ToString(CultureInfo.InvariantCulture),
                Count = 0,
            };
        }

        static string GetDisplayName(UseItemEntry entry)
        {
            if (entry == null)
                return "ID ?";
            if (!string.IsNullOrEmpty(entry.Name))
                return entry.Name;
            return "ID " + entry.ID.ToString(CultureInfo.InvariantCulture);
        }

        static TextBlock MutedText(string text, Thickness margin)
        {
            var block = new TextBlock
            {
                Text = text,
                TextWrapping = TextWrapping.Wrap,
                FontSize = 13,
                Margin = margin,
            };
            block.SetResourceReference(TextBlock.ForegroundProperty, "InactiveForegroundBrushKey");
            return block;
        }

        static Brush CreateBrush(Color color)
        {
            var brush = new SolidColorBrush(color);
            brush.Freeze();
            return brush;
        }

        void OnPreviewMouseWheel(object sender, MouseWheelEventArgs e)
        {
            if (_scroll == null || e.Delta == 0)
                return;
            if ((Keyboard.Modifiers & ModifierKeys.Control) != 0)
                return;

            e.Handled = true;
            if (!_smoothScrollTimer.IsEnabled)
                _scrollTarget = _scroll.VerticalOffset;

            _scrollTarget -= (e.Delta / 120.0) * 56.0;
            var maximum = Math.Max(0, _scroll.ScrollableHeight);
            if (_scrollTarget < 0)
                _scrollTarget = 0;
            else if (_scrollTarget > maximum)
                _scrollTarget = maximum;

            if (!_smoothScrollTimer.IsEnabled)
                _smoothScrollTimer.Start();
        }

        void OnSmoothScrollTick(object sender, EventArgs e)
        {
            if (_scroll == null)
            {
                _smoothScrollTimer.Stop();
                return;
            }

            var maximum = Math.Max(0, _scroll.ScrollableHeight);
            if (_scrollTarget > maximum)
                _scrollTarget = maximum;
            else if (_scrollTarget < 0)
                _scrollTarget = 0;

            var current = _scroll.VerticalOffset;
            var difference = _scrollTarget - current;
            if (Math.Abs(difference) < 0.5)
            {
                _scroll.ScrollToVerticalOffset(_scrollTarget);
                _smoothScrollTimer.Stop();
                return;
            }

            _scroll.ScrollToVerticalOffset(current + difference * 0.28);
        }

        void StopSmoothScroll()
        {
            _smoothScrollTimer.Stop();
            if (_scroll != null)
                _scrollTarget = _scroll.VerticalOffset;
        }
    }
}
