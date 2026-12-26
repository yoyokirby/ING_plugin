using System;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace Sakuno.KanColle.Amatsukaze.Plugin.QuestEnhance
{
    /// <summary>
    /// Tools -> "任务插件设置" page. All changes are persisted immediately.
    /// </summary>
    internal sealed class QuestEnhanceToolPane : UserControl
    {
        readonly CheckBox _enabledCheckBox;
        readonly CheckBox _textReplacementCheckBox;
        readonly CheckBox _fleetCheckCheckBox;
        readonly TextBox _idInput;
        readonly TextBlock _message;
        readonly StackPanel _idListPanel;
        readonly TextBox _kanxyDirectoryInput;
        readonly TextBlock _kanxyMessage;
        readonly TextBlock _resetMessage;

        public QuestEnhanceToolPane()
        {
            var settings = QuestBlockSettings.Instance;
            var featureSettings = QuestFeatureSettings.Instance;

            var panel = new StackPanel
            {
                Margin = new Thickness(14, 12, 14, 14),
            };

            panel.Children.Add(new TextBlock
            {
                Text = "任务插件设置",
                FontSize = 18,
                FontWeight = FontWeights.Bold,
                Margin = new Thickness(0, 0, 0, 2),
            });
            panel.Children.Add(MutedText(
                "管理任务屏蔽、任务显示和 Kanxy 数据；修改立即保存并生效。",
                new Thickness(0, 0, 0, 12)));

            var blockCard = AddCard(
                panel,
                "屏蔽任务",
                "开启后，浏览器内的游戏原生任务界面和 ING 任务面板都会隐藏指定任务。");

            _enabledCheckBox = new CheckBox
            {
                Content = "屏蔽任务功能总开关",
                IsChecked = settings.IsEnabled,
                Margin = new Thickness(0, 0, 0, 10),
            };
            blockCard.Children.Add(_enabledCheckBox);

            blockCard.Children.Add(MutedText(
                "任务数字 ID（api_no）",
                new Thickness(0, 0, 0, 4)));

            var addRow = new Grid();
            addRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            addRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            _idInput = new TextBox
            {
                VerticalContentAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 8, 0),
            };
            addRow.Children.Add(_idInput);

            var addButton = new Button
            {
                Content = "添加",
                Padding = new Thickness(12, 3, 12, 3),
            };
            addButton.Click += OnAddClicked;
            Grid.SetColumn(addButton, 1);
            addRow.Children.Add(addButton);
            blockCard.Children.Add(addRow);

            _message = new TextBlock
            {
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 6, 0, 8),
            };
            blockCard.Children.Add(_message);

            blockCard.Children.Add(SectionLabel("已屏蔽的任务"));
            blockCard.Children.Add(MutedText(
                "标题来自 Kanxy 目录中的 quest.csv；找不到时回退 ING 当前任务表。",
                new Thickness(0, 0, 0, 4)));

            _idListPanel = new StackPanel();
            blockCard.Children.Add(_idListPanel);

            blockCard.Children.Add(MutedText(
                "修改立即保存；ING 任务面板立即刷新，游戏内任务界面需要重新打开一次（重新请求 questlist）。",
                new Thickness(0, 8, 0, 0)));

            var displayCard = AddCard(
                panel,
                "任务显示",
                "默认关闭；勾选后立即保存并生效。");

            _textReplacementCheckBox = new CheckBox
            {
                Content = "启用文本替换（BasicString 任务描述）",
                IsChecked = featureSettings.TextReplacementEnabled,
                Margin = new Thickness(0, 0, 0, 2),
            };
            displayCard.Children.Add(_textReplacementCheckBox);
            displayCard.Children.Add(MutedText(
                "只替换任务描述，不改标题；游戏页面需重新打开任务界面（重新请求 questlist）才会刷新。",
                new Thickness(20, 0, 0, 8)));

            _fleetCheckCheckBox = new CheckBox
            {
                Content = "启用检查阵容（第一舰队任务编成）",
                IsChecked = featureSettings.FleetCheckEnabled,
                Margin = new Thickness(0, 0, 0, 2),
            };
            displayCard.Children.Add(_fleetCheckCheckBox);
            displayCard.Children.Add(MutedText(
                "在任务名前显示 ✅ / ❌ / ❓；关闭时不会生成新的缺失要求文件。",
                new Thickness(20, 0, 0, 0)));

            var kanxyCard = AddCard(
                panel,
                "Kanxy 数据",
                "Kanxy 目录用于更新 QuestRequirements.json（支持 Files 子目录）和读取 quest.csv 标题。目录示例：D:\\Kanxy。");

            kanxyCard.Children.Add(MutedText(
                "Kanxy.exe 所在目录",
                new Thickness(0, 0, 0, 4)));

            var kanxyRow = new Grid();
            kanxyRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            kanxyRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            _kanxyDirectoryInput = new TextBox
            {
                VerticalContentAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 8, 0),
                Text = QuestKanxySettings.Instance.Directory ?? string.Empty,
            };
            _kanxyDirectoryInput.KeyDown += OnKanxyDirectoryKeyDown;
            kanxyRow.Children.Add(_kanxyDirectoryInput);

            var kanxyButton = new Button
            {
                Content = "读取 QuestRequirements.json",
                Padding = new Thickness(12, 3, 12, 3),
            };
            kanxyButton.Click += OnKanxyUpdateClicked;
            Grid.SetColumn(kanxyButton, 1);
            kanxyRow.Children.Add(kanxyButton);
            kanxyCard.Children.Add(kanxyRow);

            _kanxyMessage = new TextBlock
            {
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 6, 0, 0),
            };
            kanxyCard.Children.Add(_kanxyMessage);

            var resetCard = AddCard(
                panel,
                "任务状态",
                "把 ING 当前任务状态重置为未加载：总览显示“未获取执行中的任务”，任务标签页需要重新打开游戏内任务界面获取数据。");

            var resetButton = new Button
            {
                Content = "重置任务状态",
                Padding = new Thickness(12, 3, 12, 3),
                HorizontalAlignment = HorizontalAlignment.Left,
            };
            resetButton.Click += OnResetClicked;
            resetCard.Children.Add(resetButton);

            _resetMessage = new TextBlock
            {
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 6, 0, 0),
            };
            resetCard.Children.Add(_resetMessage);

            _enabledCheckBox.Checked += OnEnabledChanged;
            _enabledCheckBox.Unchecked += OnEnabledChanged;
            _textReplacementCheckBox.Checked += OnTextReplacementChanged;
            _textReplacementCheckBox.Unchecked += OnTextReplacementChanged;
            _fleetCheckCheckBox.Checked += OnFleetCheckChanged;
            _fleetCheckCheckBox.Unchecked += OnFleetCheckChanged;

            Content = new ScrollViewer
            {
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
                CanContentScroll = false,
                PanningMode = PanningMode.VerticalOnly,
                Content = panel,
            };

            RefreshIDList();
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

        static TextBlock SectionLabel(string text)
        {
            return new TextBlock
            {
                Text = text,
                FontSize = 14,
                FontWeight = FontWeights.SemiBold,
                Margin = new Thickness(0, 4, 0, 4),
            };
        }

        static StackPanel AddCard(StackPanel panel, string title, string description)
        {
            var content = new StackPanel();
            content.Children.Add(new TextBlock
            {
                Text = title,
                FontSize = 15,
                FontWeight = FontWeights.Bold,
                Margin = new Thickness(0, 0, 0, 4),
            });
            if (!string.IsNullOrEmpty(description))
                content.Children.Add(MutedText(description, new Thickness(0, 0, 0, 10)));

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
            panel.Children.Add(card);
            return content;
        }

        void OnKanxyUpdateClicked(object sender, RoutedEventArgs e)
        {
            TryUpdateKanxyRequirements();
        }

        void OnKanxyDirectoryKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key != Key.Enter)
                return;

            e.Handled = true;
            TryUpdateKanxyRequirements();
        }

        void TryUpdateKanxyRequirements()
        {
            var input = (_kanxyDirectoryInput.Text ?? string.Empty).Trim();
            var result = QuestKanxySynchronizer.Update(
                input,
                QuestDisplayService.Instance.Requirements.Files.RequirementsPath);

            if (!result.Success)
            {
                _kanxyMessage.Text = result.Message;
                return;
            }

            if (!string.IsNullOrEmpty(result.Directory))
            {
                QuestKanxySettings.Instance.SetDirectory(result.Directory);
                _kanxyDirectoryInput.Text = result.Directory;
            }

            QuestDisplayService.Instance.RefreshNow();
            RefreshIDList();
            _kanxyMessage.Text = result.Message + (QuestFeatureSettings.Instance.FleetCheckEnabled
                ? " 任务要求已重新加载。"
                : " 检查阵容功能当前关闭，开启后才会读取新要求。");
        }

        void OnEnabledChanged(object sender, RoutedEventArgs e)
        {
            var enabled = _enabledCheckBox.IsChecked == true;
            QuestBlockSettings.Instance.SetEnabled(enabled);
            _message.Text = enabled
                ? "屏蔽任务功能已开启。"
                : "屏蔽任务功能已关闭。";
            RefreshQuestDisplay();
        }

        void OnTextReplacementChanged(object sender, RoutedEventArgs e)
        {
            QuestFeatureSettings.Instance.SetTextReplacementEnabled(
                _textReplacementCheckBox.IsChecked == true);
            QuestDisplayService.Instance.RefreshNow();
        }

        void OnFleetCheckChanged(object sender, RoutedEventArgs e)
        {
            QuestFeatureSettings.Instance.SetFleetCheckEnabled(
                _fleetCheckCheckBox.IsChecked == true);
            QuestDisplayService.Instance.RefreshNow();
        }

        void OnAddClicked(object sender, RoutedEventArgs e)
        {
            var text = (_idInput.Text ?? string.Empty).Trim();
            int id;
            if (!int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out id) || id <= 0)
            {
                _message.Text = "请输入正整数的任务数字 ID。";
                return;
            }

            if (!QuestBlockSettings.Instance.Add(id))
            {
                _message.Text = "该任务 ID 已在屏蔽列表中。";
                return;
            }

            _idInput.Text = string.Empty;
            RefreshIDList();
            _message.Text = "已添加屏蔽任务 ID：" + id.ToString(CultureInfo.InvariantCulture);
            RefreshQuestDisplay();
        }

        void OnRemoveClicked(object sender, RoutedEventArgs e)
        {
            var button = sender as Button;
            if (button == null || !(button.Tag is int))
                return;

            var id = (int)button.Tag;
            if (!QuestBlockSettings.Instance.Remove(id))
                return;

            RefreshIDList();
            _message.Text = "已移除屏蔽任务 ID：" + id.ToString(CultureInfo.InvariantCulture);
            RefreshQuestDisplay();
        }

        void RefreshIDList()
        {
            _idListPanel.Children.Clear();

            var ids = QuestBlockSettings.Instance.GetIDsSnapshot();
            if (ids.Length == 0)
            {
                _idListPanel.Children.Add(new TextBlock
                {
                    Text = "尚未添加。",
                    Margin = new Thickness(0, 0, 0, 4),
                });
                return;
            }

            foreach (var id in ids)
            {
                var row = new Grid
                {
                    Margin = new Thickness(0, 0, 0, 4),
                };
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(80) });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

                var idText = new TextBlock
                {
                    Text = id.ToString(CultureInfo.InvariantCulture),
                    VerticalAlignment = VerticalAlignment.Center,
                };
                row.Children.Add(idText);

                var title = QuestTitleStore.GetTitle(id);
                if (string.IsNullOrEmpty(title))
                    title = "（未找到标题）";
                var titleText = new TextBlock
                {
                    Text = title,
                    TextWrapping = TextWrapping.Wrap,
                    VerticalAlignment = VerticalAlignment.Center,
                    Margin = new Thickness(0, 0, 8, 0),
                    ToolTip = title,
                };
                Grid.SetColumn(titleText, 1);
                row.Children.Add(titleText);

                var removeButton = new Button
                {
                    Content = "移除",
                    Tag = id,
                    Padding = new Thickness(10, 2, 10, 2),
                    VerticalAlignment = VerticalAlignment.Center,
                };
                removeButton.Click += OnRemoveClicked;
                Grid.SetColumn(removeButton, 2);
                row.Children.Add(removeButton);

                _idListPanel.Children.Add(row);
            }
        }

        static void RefreshQuestDisplay()
        {
            QuestBlockDisplay.RebuildFromTable();
        }

        void OnResetClicked(object sender, RoutedEventArgs e)
        {
            _resetMessage.Text = QuestResetService.TryReset()
                ? "任务状态已重置。请重新打开游戏内任务界面获取任务数据。"
                : "重置任务状态失败，请查看 questenhance.log。";
        }
    }
}
