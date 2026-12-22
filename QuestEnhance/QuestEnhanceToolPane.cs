using System;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;

namespace Sakuno.KanColle.Amatsukaze.Plugin.QuestEnhance
{
    /// <summary>
    /// Tools -> "设置屏蔽任务列表" page. All changes are persisted immediately.
    /// </summary>
    internal sealed class QuestEnhanceToolPane : UserControl
    {
        readonly CheckBox _enabledCheckBox;
        readonly TextBox _idInput;
        readonly TextBlock _message;
        readonly StackPanel _idListPanel;

        public QuestEnhanceToolPane()
        {
            var settings = QuestBlockSettings.Instance;

            var panel = new StackPanel
            {
                Margin = new Thickness(12),
            };

            panel.Children.Add(new TextBlock
            {
                Text = "设置屏蔽任务列表",
                FontSize = 16,
                FontWeight = FontWeights.Bold,
                Margin = new Thickness(0, 0, 0, 8),
            });

            panel.Children.Add(new TextBlock
            {
                Text = "开启后，所有经过 ING 的 api_get_member/questlist 响应都会移除下列任务 api_no；浏览器内的游戏原生任务界面和 ING 任务面板都不再显示这些任务。",
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 0, 0, 8),
            });

            _enabledCheckBox = new CheckBox
            {
                Content = "屏蔽任务功能总开关",
                IsChecked = settings.IsEnabled,
                Margin = new Thickness(0, 0, 0, 12),
            };
            panel.Children.Add(_enabledCheckBox);

            panel.Children.Add(new TextBlock
            {
                Text = "添加屏蔽任务",
                FontSize = 14,
                FontWeight = FontWeights.Bold,
                Margin = new Thickness(0, 0, 0, 4),
            });

            panel.Children.Add(new TextBlock
            {
                Text = "任务数字 ID（api_no）",
                Margin = new Thickness(0, 0, 0, 4),
            });

            var addRow = new StackPanel
            {
                Orientation = Orientation.Horizontal,
            };
            _idInput = new TextBox
            {
                Width = 160,
                VerticalContentAlignment = VerticalAlignment.Center,
            };
            addRow.Children.Add(_idInput);

            var addButton = new Button
            {
                Content = "添加",
                Padding = new Thickness(12, 3, 12, 3),
                Margin = new Thickness(8, 0, 0, 0),
            };
            addButton.Click += OnAddClicked;
            addRow.Children.Add(addButton);
            panel.Children.Add(addRow);

            _message = new TextBlock
            {
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 6, 0, 8),
            };
            panel.Children.Add(_message);

            panel.Children.Add(new TextBlock
            {
                Text = "已屏蔽的任务 ID",
                FontSize = 14,
                FontWeight = FontWeights.Bold,
                Margin = new Thickness(0, 0, 0, 4),
            });

            _idListPanel = new StackPanel();
            panel.Children.Add(_idListPanel);

            panel.Children.Add(new TextBlock
            {
                Text = "修改会立即保存并生效；ING 的任务面板会立即刷新，浏览器内的游戏原生任务界面需要重新打开一次任务界面（重新请求 questlist）才会应用新的屏蔽设置。",
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 10, 0, 14),
            });

            panel.Children.Add(new TextBlock
            {
                Text = "重置任务状态",
                FontSize = 14,
                FontWeight = FontWeights.Bold,
                Margin = new Thickness(0, 0, 0, 4),
            });

            panel.Children.Add(new TextBlock
            {
                Text = "把 ING 当前任务状态重置为未加载：总览显示“未获取执行中的任务”，任务标签页需要重新打开游戏内任务界面获取数据。",
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 0, 0, 8),
            });

            var resetButton = new Button
            {
                Content = "重置任务状态",
                Padding = new Thickness(12, 3, 12, 3),
                HorizontalAlignment = HorizontalAlignment.Left,
            };
            resetButton.Click += OnResetClicked;
            panel.Children.Add(resetButton);

            _enabledCheckBox.Checked += OnEnabledChanged;
            _enabledCheckBox.Unchecked += OnEnabledChanged;

            Content = new ScrollViewer
            {
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
                Content = panel,
            };

            RefreshIDList();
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
                var row = new StackPanel
                {
                    Orientation = Orientation.Horizontal,
                    Margin = new Thickness(0, 0, 0, 4),
                };

                row.Children.Add(new TextBlock
                {
                    Text = id.ToString(CultureInfo.InvariantCulture),
                    Width = 80,
                    VerticalAlignment = VerticalAlignment.Center,
                });

                var removeButton = new Button
                {
                    Content = "移除",
                    Tag = id,
                    Padding = new Thickness(10, 2, 10, 2),
                };
                removeButton.Click += OnRemoveClicked;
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
            _message.Text = QuestResetService.TryReset()
                ? "任务状态已重置。请重新打开游戏内任务界面获取任务数据。"
                : "重置任务状态失败，请查看 questenhance.log。";
        }
    }
}
