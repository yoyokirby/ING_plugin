using Sakuno.KanColle.Amatsukaze.Game;
using Sakuno.KanColle.Amatsukaze.Game.Models;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace Sakuno.KanColle.Amatsukaze.Plugin.SlotItemCheck
{
    internal sealed class SlotItemCheckToolPane : UserControl
    {
        static readonly SolidColorBrush RootBrush = Brush(0x1B, 0x1B, 0x1C);
        static readonly SolidColorBrush HeaderBrush = Brush(0x2D, 0x2D, 0x30);
        static readonly SolidColorBrush SurfaceBrush = Brush(0x2D, 0x2D, 0x30);
        static readonly SolidColorBrush InnerBrush = Brush(0x25, 0x25, 0x26);
        static readonly SolidColorBrush CardBorderBrush = Brush(0x3F, 0x3F, 0x46);
        static readonly SolidColorBrush ActiveTextBrush = Brush(0xF1, 0xF1, 0xF1);
        static readonly SolidColorBrush MainBrush = Brush(0xC8, 0xC8, 0xC8);
        static readonly SolidColorBrush MutedBrush = Brush(0x9A, 0x9A, 0x9A);
        static readonly SolidColorBrush AccentBrush = Brush(0x4E, 0xA1, 0xE0);
        static readonly SolidColorBrush GoldBrush = Brush(0xF2, 0xC9, 0x4C);
        static readonly SolidColorBrush CheckOkBrush = Brush(0x6F, 0xCF, 0x97);
        static readonly SolidColorBrush CheckFailBrush = Brush(0xEB, 0x57, 0x57);

        readonly DispatcherTimer _timer;
        readonly DispatcherTimer _smoothScrollTimer;
        readonly SlotItemCheckSettings _settings;
        double _scrollTarget;
        readonly List<ChecklistCardView> _cards = new List<ChecklistCardView>();
        readonly HashSet<SlotItemChecklist> _editing = new HashSet<SlotItemChecklist>();

        SlotItemInventory _inventory = new SlotItemInventory();
        string _inventorySignature = "<unseen>";
        bool _loaded;
        StackPanel _cardsHost;
        ScrollViewer _cardsScroll;

        internal SlotItemCheckToolPane()
            : this(SlotItemCheckSettings.Instance)
        {
        }

        internal SlotItemCheckToolPane(SlotItemCheckSettings settings)
        {
            if (settings == null)
                throw new ArgumentNullException("settings");

            _settings = settings;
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

            BuildPage();
        }

        sealed class ChecklistCardView
        {
            internal SlotItemChecklist Model;
            internal Border Root;
            internal TextBlock StatusText;
            internal TextBox TitleBox;
            internal StackPanel RequirementsHost;
            internal readonly List<RequirementRowView> Rows = new List<RequirementRowView>();
        }

        sealed class RequirementRowView
        {
            internal SlotItemCheckRequirement Model;
            internal Border Root;
            internal TextBox IDsBox;
            internal TextBox TargetBox;
            internal TextBlock StatusText;
        }

        void BuildPage()
        {
            _timer.Stop();
            _cards.Clear();
            _editing.Clear();

            foreach (var checklist in _settings.Checklists)
            {
                if (!IsChecklistComplete(checklist))
                    _editing.Add(checklist);
            }

            var root = new Grid { Background = RootBrush };
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

            var header = new Border
            {
                Background = HeaderBrush,
                Height = 44,
                Padding = new Thickness(10, 2, 10, 2),
                BorderBrush = CardBorderBrush,
                BorderThickness = new Thickness(0, 0, 0, 1),
            };
            Grid.SetRow(header, 0);
            root.Children.Add(header);

            var headerGrid = new Grid();
            headerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            headerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            header.Child = headerGrid;

            var title = Text("装备数量检查", 17, ActiveTextBrush, FontWeights.Bold);
            title.VerticalAlignment = VerticalAlignment.Center;
            headerGrid.Children.Add(title);

            var addChecklist = new Button
            {
                Content = "新建清单",
                Padding = new Thickness(10, 2, 10, 2),
                FontSize = 14,
                VerticalAlignment = VerticalAlignment.Center,
                Cursor = System.Windows.Input.Cursors.Hand,
            };
            addChecklist.Click += OnAddChecklistClicked;
            Grid.SetColumn(addChecklist, 1);
            headerGrid.Children.Add(addChecklist);

            _cardsScroll = new ScrollViewer
            {
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
                CanContentScroll = false,
                PanningMode = PanningMode.VerticalOnly,
                Padding = new Thickness(6, 4, 2, 6),
            };
            _cardsScroll.PreviewMouseWheel += OnCardsPreviewMouseWheel;
            Grid.SetRow(_cardsScroll, 1);
            root.Children.Add(_cardsScroll);

            _cardsHost = new StackPanel();
            _cardsScroll.Content = _cardsHost;

            Content = root;
            if (_loaded)
                _timer.Start();

            RebuildCards(null);
            RefreshInventory(true);
        }

        void OnLoaded(object sender, RoutedEventArgs e)
        {
            _loaded = true;
            _timer.Start();
            RefreshInventory(true);
        }

        void OnUnloaded(object sender, RoutedEventArgs e)
        {
            _loaded = false;
            _timer.Stop();
            _smoothScrollTimer.Stop();
        }

        void OnTimerTick(object sender, EventArgs e)
        {
            if (_loaded)
                RefreshInventory(false);
        }

        void OnCardsPreviewMouseWheel(object sender, MouseWheelEventArgs e)
        {
            if (_cardsScroll == null || e.Delta == 0)
                return;
            if ((Keyboard.Modifiers & ModifierKeys.Control) != 0)
                return;

            e.Handled = true;
            if (!_smoothScrollTimer.IsEnabled)
                _scrollTarget = _cardsScroll.VerticalOffset;

            // A physical-pixel wheel step (about 56 px per notch) with short
            // easing feels much less sticky than WPF's item-sized logical scroll.
            _scrollTarget -= (e.Delta / 120.0) * 56.0;
            var maximum = Math.Max(0, _cardsScroll.ScrollableHeight);
            if (_scrollTarget < 0)
                _scrollTarget = 0;
            else if (_scrollTarget > maximum)
                _scrollTarget = maximum;

            if (!_smoothScrollTimer.IsEnabled)
                _smoothScrollTimer.Start();
        }

        void OnSmoothScrollTick(object sender, EventArgs e)
        {
            if (_cardsScroll == null)
            {
                _smoothScrollTimer.Stop();
                return;
            }

            var maximum = Math.Max(0, _cardsScroll.ScrollableHeight);
            if (_scrollTarget > maximum)
                _scrollTarget = maximum;
            else if (_scrollTarget < 0)
                _scrollTarget = 0;

            var current = _cardsScroll.VerticalOffset;
            var difference = _scrollTarget - current;
            if (Math.Abs(difference) < 0.5)
            {
                _cardsScroll.ScrollToVerticalOffset(_scrollTarget);
                _smoothScrollTimer.Stop();
                return;
            }

            _cardsScroll.ScrollToVerticalOffset(current + difference * 0.28);
        }

        void StopSmoothScroll()
        {
            _smoothScrollTimer.Stop();
            if (_cardsScroll != null)
                _scrollTarget = _cardsScroll.VerticalOffset;
        }

        bool IsChecklistComplete(SlotItemChecklist checklist)
        {
            if (checklist == null)
                return false;
            if (checklist.Requirements == null || checklist.Requirements.Count == 0)
                return true;

            for (var i = 0; i < checklist.Requirements.Count; i++)
            {
                var requirement = checklist.Requirements[i];
                if (requirement == null)
                    return false;

                List<int> ids;
                string error;
                if (!SlotItemCheckParser.TryParseEquipmentIDs(requirement.EquipmentIDsText, out ids, out error))
                    return false;

                int target;
                if (!SlotItemCheckParser.TryParseTarget(requirement.TargetText, out target, out error))
                    return false;
            }
            return true;
        }

        void RebuildCards(SlotItemChecklist scrollTo)
        {
            if (_cardsHost == null)
                return;

            StopSmoothScroll();
            var offset = _cardsScroll != null ? _cardsScroll.VerticalOffset : 0;
            _cardsHost.Children.Clear();
            _cards.Clear();

            var checklists = _settings.Checklists;
            if (checklists.Count == 0)
            {
                _cardsHost.Children.Add(BuildEmptyHint());
                return;
            }

            for (var i = 0; i < checklists.Count; i++)
            {
                var model = checklists[i];
                var card = BuildCard(model, i, checklists.Count);
                _cards.Add(card);
                _cardsHost.Children.Add(card.Root);
            }

            UpdateAllCardResults();

            if (scrollTo != null)
            {
                for (var i = 0; i < _cards.Count; i++)
                {
                    if (_cards[i].Model == scrollTo)
                    {
                        _cards[i].Root.BringIntoView();
                        break;
                    }
                }
            }
            else if (_cardsScroll != null && offset > 0)
            {
                _cardsScroll.ScrollToVerticalOffset(offset);
            }
        }

        FrameworkElement BuildEmptyHint()
        {
            var panel = new StackPanel
            {
                Margin = new Thickness(6, 10, 6, 10),
            };
            panel.Children.Add(Text("还没有检查清单。点击右上角“新建清单”。", 15, MainBrush, FontWeights.Normal));
            var hint = Text(
                "装备 ID 可用 + 分隔（如 13+14）。完成后显示装备图标、名称和数量；需要修改时点“编辑”。\n" +
                "示例：标题「継戦支援能力の整備」，要求「7 → 8」「25 → 4」「13+14 → 6」。",
                13, MutedBrush, FontWeights.Normal);
            hint.TextWrapping = TextWrapping.Wrap;
            hint.LineHeight = 20;
            hint.Margin = new Thickness(0, 4, 0, 0);
            panel.Children.Add(hint);
            return panel;
        }

        ChecklistCardView BuildCard(SlotItemChecklist model, int index, int count)
        {
            var editing = _editing.Contains(model);
            var card = new ChecklistCardView { Model = model };
            card.Root = new Border
            {
                Background = SurfaceBrush,
                BorderBrush = CardBorderBrush,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(2),
                Padding = new Thickness(8, 6, 8, 6),
                Margin = new Thickness(0, 0, 0, 5),
            };
            var content = new StackPanel();
            card.Root.Child = content;

            var header = new Grid();
            header.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            content.Children.Add(header);

            if (editing)
            {
                card.TitleBox = new TextBox
                {
                    Text = model.Title ?? string.Empty,
                    FontSize = 16,
                    FontWeight = FontWeights.SemiBold,
                    VerticalContentAlignment = VerticalAlignment.Center,
                    Margin = new Thickness(0, 0, 6, 0),
                    ToolTip = "清单标题",
                };
                card.TitleBox.TextChanged += delegate
                {
                    model.Title = card.TitleBox.Text ?? string.Empty;
                    _settings.Save();
                };
                header.Children.Add(card.TitleBox);
            }
            else
            {
                var title = Text(
                    string.IsNullOrWhiteSpace(model.Title) ? "（无标题）" : model.Title,
                    16, ActiveTextBrush, FontWeights.SemiBold);
                title.VerticalAlignment = VerticalAlignment.Center;
                title.TextTrimming = TextTrimming.CharacterEllipsis;
                title.Margin = new Thickness(0, 0, 6, 0);
                header.Children.Add(title);
            }

            card.StatusText = Text(string.Empty, 13, MutedBrush, FontWeights.SemiBold);
            card.StatusText.VerticalAlignment = VerticalAlignment.Center;
            card.StatusText.Margin = new Thickness(6, 0, 4, 0);
            Grid.SetColumn(card.StatusText, 1);
            header.Children.Add(card.StatusText);

            var moveUp = SmallButton("↑");
            moveUp.ToolTip = "上移清单";
            moveUp.IsEnabled = index > 0;
            moveUp.Click += delegate { MoveChecklist(model, -1); };
            Grid.SetColumn(moveUp, 2);
            header.Children.Add(moveUp);

            var moveDown = SmallButton("↓");
            moveDown.ToolTip = "下移清单";
            moveDown.IsEnabled = index + 1 < count;
            moveDown.Click += delegate { MoveChecklist(model, 1); };
            Grid.SetColumn(moveDown, 3);
            header.Children.Add(moveDown);

            var edit = SmallButton(editing ? "完成" : "编辑");
            edit.ToolTip = editing ? "确认并返回显示模式" : "编辑标题、装备 ID 和目标数量";
            if (editing)
                edit.Click += delegate { CompleteChecklist(model); };
            else
                edit.Click += delegate { StartEditing(model); };
            Grid.SetColumn(edit, 4);
            header.Children.Add(edit);

            var delete = SmallButton("删除");
            delete.Foreground = CheckFailBrush;
            delete.ToolTip = "删除清单";
            delete.Click += delegate { DeleteChecklist(model); };
            Grid.SetColumn(delete, 5);
            header.Children.Add(delete);

            card.RequirementsHost = new StackPanel();
            card.RequirementsHost.Margin = new Thickness(0, 4, 0, 0);
            content.Children.Add(card.RequirementsHost);

            if (model.Requirements == null || model.Requirements.Count == 0)
            {
                var none = Text(editing ? "尚未添加装备要求。" : "未设置要求。", 14, MutedBrush, FontWeights.Normal);
                none.Margin = new Thickness(0, 2, 0, 2);
                content.Children.Add(none);
            }
            else
            {
                for (var i = 0; i < model.Requirements.Count; i++)
                {
                    var row = editing
                        ? BuildEditRequirementRow(card, model, model.Requirements[i])
                        : BuildViewRequirementRow(card, model, model.Requirements[i]);
                    card.Rows.Add(row);
                    card.RequirementsHost.Children.Add(row.Root);
                }
            }

            if (editing)
            {
                var addRequirement = new Button
                {
                    Content = "添加装备要求",
                    Padding = new Thickness(8, 1, 8, 1),
                    FontSize = 13,
                    HorizontalAlignment = HorizontalAlignment.Left,
                    Margin = new Thickness(0, 4, 0, 0),
                    Cursor = System.Windows.Input.Cursors.Hand,
                };
                addRequirement.Click += delegate
                {
                    if (model.Requirements == null)
                        model.Requirements = new List<SlotItemCheckRequirement>();
                    model.Requirements.Add(new SlotItemCheckRequirement());
                    _settings.Save();
                    RebuildCards(model);
                };
                content.Children.Add(addRequirement);
            }

            return card;
        }

        RequirementRowView BuildViewRequirementRow(
            ChecklistCardView card,
            SlotItemChecklist checklist,
            SlotItemCheckRequirement requirement)
        {
            var row = new RequirementRowView { Model = requirement };
            row.Root = new Border
            {
                Background = InnerBrush,
                CornerRadius = new CornerRadius(2),
                Padding = new Thickness(6, 4, 6, 4),
                Margin = new Thickness(0, 2, 0, 0),
            };
            var content = new StackPanel();
            row.Root.Child = content;

            var result = SlotItemCheckEvaluator.EvaluateRequirement(requirement, _inventory);
            var equipment = new WrapPanel();
            content.Children.Add(equipment);

            if (result.Valid)
            {
                for (var i = 0; i < result.EquipmentIDs.Count; i++)
                {
                    if (i > 0)
                        equipment.Children.Add(Text(" / ", 14, MutedBrush, FontWeights.Normal));
                    equipment.Children.Add(BuildEquipmentEntry(result.EquipmentIDs[i]));
                }

                var target = Text("目标 " + result.Target.ToString(CultureInfo.InvariantCulture),
                    14, AccentBrush, FontWeights.Normal);
                target.VerticalAlignment = VerticalAlignment.Center;
                target.Margin = new Thickness(10, 0, 0, 0);
                equipment.Children.Add(target);
            }
            else
            {
                equipment.Children.Add(Text(result.Error, 14, CheckFailBrush, FontWeights.Normal));
            }

            row.StatusText = Text(string.Empty, 14, MainBrush, FontWeights.Normal);
            row.StatusText.Margin = new Thickness(0, 2, 0, 0);
            row.StatusText.TextWrapping = TextWrapping.NoWrap;
            content.Children.Add(row.StatusText);

            return row;
        }

        FrameworkElement BuildEquipmentEntry(int equipmentID)
        {
            var entry = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                VerticalAlignment = VerticalAlignment.Center,
            };

            EquipmentInfo info = GetEquipmentInfo(equipmentID);
            string name;
            if (info == null)
            {
                name = "ID " + equipmentID.ToString(CultureInfo.InvariantCulture) + "（未找到装备）";
            }
            else
            {
                var icon = SlotItemCheckIconFactory.Create(info.Icon);
                if (icon != null)
                {
                    icon.Margin = new Thickness(0, 0, 3, 0);
                    icon.VerticalAlignment = VerticalAlignment.Center;
                    entry.Children.Add(icon);
                }

                name = info.TranslatedName;
                if (string.IsNullOrEmpty(name))
                    name = info.Name ?? "ID " + equipmentID.ToString(CultureInfo.InvariantCulture);
            }

            var label = Text(name, 14, MainBrush, FontWeights.Normal);
            label.VerticalAlignment = VerticalAlignment.Center;
            entry.ToolTip = "ID " + equipmentID.ToString(CultureInfo.InvariantCulture) + " " + name;
            entry.Children.Add(label);
            return entry;
        }

        static EquipmentInfo GetEquipmentInfo(int equipmentID)
        {
            try
            {
                var game = KanColleGame.Current;
                if (game == null || game.MasterInfo == null || game.MasterInfo.Equipment == null)
                    return null;
                EquipmentInfo info;
                return game.MasterInfo.Equipment.TryGetValue(equipmentID, out info) ? info : null;
            }
            catch
            {
                return null;
            }
        }

        RequirementRowView BuildEditRequirementRow(
            ChecklistCardView card,
            SlotItemChecklist checklist,
            SlotItemCheckRequirement requirement)
        {
            var row = new RequirementRowView { Model = requirement };
            row.Root = new Border
            {
                Background = InnerBrush,
                CornerRadius = new CornerRadius(2),
                Padding = new Thickness(6, 4, 6, 4),
                Margin = new Thickness(0, 2, 0, 0),
            };
            var content = new StackPanel();
            row.Root.Child = content;

            var inputGrid = new Grid();
            inputGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            inputGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            inputGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            inputGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            inputGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            content.Children.Add(inputGrid);

            var idLabel = Text("装备 ID", 13, MutedBrush, FontWeights.Normal);
            idLabel.VerticalAlignment = VerticalAlignment.Center;
            idLabel.Margin = new Thickness(0, 0, 4, 0);
            inputGrid.Children.Add(idLabel);

            row.IDsBox = new TextBox
            {
                Text = requirement.EquipmentIDsText ?? string.Empty,
                FontSize = 14,
                VerticalContentAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 6, 0),
                ToolTip = "装备图鉴 ID（master ID）；多个用 + 分隔，例如 13+14",
            };
            row.IDsBox.TextChanged += delegate
            {
                requirement.EquipmentIDsText = row.IDsBox.Text ?? string.Empty;
                _settings.Save();
                UpdateCardResults(card);
            };
            Grid.SetColumn(row.IDsBox, 1);
            inputGrid.Children.Add(row.IDsBox);

            var targetLabel = Text("目标", 13, MutedBrush, FontWeights.Normal);
            targetLabel.VerticalAlignment = VerticalAlignment.Center;
            targetLabel.Margin = new Thickness(6, 0, 4, 0);
            Grid.SetColumn(targetLabel, 2);
            inputGrid.Children.Add(targetLabel);

            row.TargetBox = new TextBox
            {
                Text = requirement.TargetText ?? string.Empty,
                FontSize = 14,
                Width = 56,
                VerticalContentAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 6, 0),
                ToolTip = "目标数量",
            };
            row.TargetBox.TextChanged += delegate
            {
                requirement.TargetText = row.TargetBox.Text ?? string.Empty;
                _settings.Save();
                UpdateCardResults(card);
            };
            Grid.SetColumn(row.TargetBox, 3);
            inputGrid.Children.Add(row.TargetBox);

            var remove = new Button
            {
                Content = "移除",
                FontSize = 13,
                Padding = new Thickness(6, 1, 6, 1),
                Cursor = System.Windows.Input.Cursors.Hand,
                ToolTip = "移除这条要求",
            };
            remove.Click += delegate
            {
                if (checklist.Requirements == null)
                    return;
                checklist.Requirements.Remove(requirement);
                _settings.Save();
                RebuildCards(checklist);
            };
            Grid.SetColumn(remove, 4);
            inputGrid.Children.Add(remove);

            row.StatusText = Text(string.Empty, 14, MainBrush, FontWeights.Normal);
            row.StatusText.Margin = new Thickness(0, 3, 0, 0);
            row.StatusText.TextWrapping = TextWrapping.NoWrap;
            content.Children.Add(row.StatusText);
            return row;
        }

        void UpdateAllCardResults()
        {
            for (var i = 0; i < _cards.Count; i++)
                UpdateCardResults(_cards[i]);
        }

        void UpdateCardResults(ChecklistCardView card)
        {
            if (card == null || card.Model == null)
                return;

            var result = SlotItemCheckEvaluator.EvaluateChecklist(card.Model, _inventory);
            // An editing checklist may have invalid inputs; show the calculated status
            // until the user fixes them or completes the edit.
            ApplyChecklistStatus(card, result.State);

            for (var i = 0; i < card.Rows.Count && i < result.Requirements.Count; i++)
                ApplyRequirementResult(card.Rows[i], result.Requirements[i]);
        }

        void ApplyChecklistStatus(ChecklistCardView card, SlotItemChecklistState state)
        {
            card.StatusText.Text = SlotItemCheckPresentation.ChecklistStatus(state);
            card.StatusText.Foreground = StateBrush(state);
        }

        static Brush StateBrush(SlotItemChecklistState state)
        {
            switch (state)
            {
                case SlotItemChecklistState.Ready:
                    return CheckOkBrush;
                case SlotItemChecklistState.Strip:
                    return GoldBrush;
                case SlotItemChecklistState.Shortage:
                case SlotItemChecklistState.Invalid:
                    return CheckFailBrush;
                default:
                    return MutedBrush;
            }
        }

        void ApplyRequirementResult(RequirementRowView row, SlotItemCheckRequirementResult result)
        {
            row.StatusText.Text = SlotItemCheckPresentation.RequirementStatus(result);
            row.StatusText.ToolTip = SlotItemCheckPresentation.RequirementToolTip(result);
            if (!result.Valid)
                row.StatusText.Foreground = CheckFailBrush;
            else
                row.StatusText.Foreground = StateBrushForRequirement(result.State);
        }

        static Brush StateBrushForRequirement(SlotItemCheckRequirementState state)
        {
            switch (state)
            {
                case SlotItemCheckRequirementState.Ready:
                    return CheckOkBrush;
                case SlotItemCheckRequirementState.Strip:
                    return GoldBrush;
                default:
                    return CheckFailBrush;
            }
        }

        void StartEditing(SlotItemChecklist model)
        {
            _editing.Add(model);
            RebuildCards(model);
        }

        void CompleteChecklist(SlotItemChecklist model)
        {
            if (!IsChecklistComplete(model))
            {
                MessageBox.Show(
                    "装备 ID 或目标数量仍有误。请修正后再完成。",
                    "装备数量检查",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                return;
            }

            _editing.Remove(model);
            _settings.Save();
            RebuildCards(model);
        }

        void RefreshInventory(bool force)
        {
            var inventory = SlotItemInventory.BuildFromGame();
            var signature = inventory.Signature();
            if (!force && string.Equals(signature, _inventorySignature, StringComparison.Ordinal))
                return;

            _inventory = inventory;
            _inventorySignature = signature;
            UpdateAllCardResults();
        }

        void OnAddChecklistClicked(object sender, RoutedEventArgs e)
        {
            var checklist = new SlotItemChecklist
            {
                Title = "新清单",
                Requirements = new List<SlotItemCheckRequirement> { new SlotItemCheckRequirement() },
            };
            _settings.Checklists.Add(checklist);
            _editing.Add(checklist);
            _settings.Save();
            RebuildCards(checklist);
            StopSmoothScroll();
            if (_cards.Count > 0)
                _cardsScroll.ScrollToEnd();
        }

        void MoveChecklist(SlotItemChecklist model, int delta)
        {
            var checklists = _settings.Checklists;
            var index = IndexOfChecklist(model);
            var next = index + delta;
            if (index < 0 || next < 0 || next >= checklists.Count)
                return;

            var item = checklists[index];
            checklists.RemoveAt(index);
            checklists.Insert(next, item);
            _settings.Save();
            RebuildCards(model);
        }

        void DeleteChecklist(SlotItemChecklist model)
        {
            var index = IndexOfChecklist(model);
            if (index < 0)
                return;

            var title = string.IsNullOrWhiteSpace(model.Title) ? "（无标题）" : model.Title;
            var answer = MessageBox.Show(
                "确定删除清单“" + title + "”吗？",
                "SlotItemCheck",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);
            if (answer != MessageBoxResult.Yes)
                return;

            _settings.Checklists.RemoveAt(index);
            _editing.Remove(model);
            _settings.Save();
            RebuildCards(null);
        }

        int IndexOfChecklist(SlotItemChecklist model)
        {
            var checklists = _settings.Checklists;
            for (var i = 0; i < checklists.Count; i++)
            {
                if (ReferenceEquals(checklists[i], model))
                    return i;
            }
            return -1;
        }

        Button SmallButton(string text)
        {
            return new Button
            {
                Content = text,
                FontSize = 13,
                Padding = new Thickness(6, 1, 6, 1),
                Margin = new Thickness(2, 0, 0, 0),
                VerticalAlignment = VerticalAlignment.Center,
                Cursor = System.Windows.Input.Cursors.Hand,
            };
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

        static SolidColorBrush Brush(byte r, byte g, byte b)
        {
            var brush = new SolidColorBrush(Color.FromRgb(r, g, b));
            brush.Freeze();
            return brush;
        }
    }
}
