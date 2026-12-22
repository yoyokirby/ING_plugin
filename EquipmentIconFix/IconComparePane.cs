using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using System.Windows.Media;

namespace Sakuno.KanColle.Amatsukaze.Plugin.EquipmentIconFix
{
    /// <summary>
    /// Read-only comparison tool pane: official/base icon templates versus
    /// the merged templates (base + extra JSON + SVG icons).
    /// </summary>
    public sealed class IconComparePane : UserControl
    {
        static readonly int[] PreviewSizes = { 18, 20, 22, 24, 32, 48 };

        readonly Dictionary<int, string> _originalTypes = new Dictionary<int, string>();
        readonly Dictionary<int, string> _currentTypes = new Dictionary<int, string>();
        readonly ResourceDictionary _originalShared = new ResourceDictionary();
        readonly ResourceDictionary _currentShared = new ResourceDictionary();
        readonly Dictionary<int, ControlTemplate> _originalTemplates = new Dictionary<int, ControlTemplate>();
        readonly Dictionary<int, ControlTemplate> _currentTemplates = new Dictionary<int, ControlTemplate>();
        readonly Dictionary<int, string> _originalErrors = new Dictionary<int, string>();
        readonly Dictionary<int, string> _currentErrors = new Dictionary<int, string>();

        readonly WrapPanel _originalPanel = new WrapPanel();
        readonly WrapPanel _currentPanel = new WrapPanel();
        readonly WrapPanel _sideBySidePanel = new WrapPanel();
        readonly CheckBox _onlyChangesCheckBox;
        readonly ComboBox _sizeBox;
        readonly TextBlock _summary;
        bool _ready;

        public IconComparePane(JObject originalPack, JObject currentPack)
        {
            LoadPack(originalPack, _originalTypes, _originalShared);
            LoadPack(currentPack, _currentTypes, _currentShared);

            SetResourceReference(Control.BackgroundProperty, "BackgroundBrushKey");
            SetResourceReference(Control.ForegroundProperty, "ForegroundBrushKey");

            _onlyChangesCheckBox = new CheckBox
            {
                Content = "只显示有变化的图标",
                IsChecked = true,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 12, 0)
            };

            _sizeBox = new ComboBox
            {
                Width = 90,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(4, 0, 0, 0)
            };
            _sizeBox.Items.Add("18 px");
            _sizeBox.Items.Add("20 px");
            _sizeBox.Items.Add("22 px");
            _sizeBox.Items.Add("24 px");
            _sizeBox.Items.Add("32 px");
            _sizeBox.Items.Add("48 px");
            _sizeBox.SelectedIndex = 3;

            _summary = new TextBlock
            {
                FontSize = 11,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(14, 0, 0, 0)
            };

            var root = new Grid { Margin = new Thickness(10) };
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

            var header = new StackPanel();
            header.Children.Add(new TextBlock
            {
                Text = "装备图标对比",
                FontSize = 18,
                FontWeight = FontWeights.Bold
            });
            header.Children.Add(new TextBlock
            {
                Text = "原版 = 插件内置官方基础图标（原版缺少的类型显示 ?）；新版 = 基础包 + extra JSON + icons 目录里的 SVG。水爆/爆雷等按装备数据切换的变体只在实际装备列表里生效，这里预览的是对应图标 id 的默认模板。这里只做预览，不会改动 ING 的实际图标数据。",
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 4, 0, 0)
            });
            Grid.SetRow(header, 0);
            root.Children.Add(header);

            var options = new WrapPanel { Margin = new Thickness(0, 8, 0, 6) };
            options.Children.Add(_onlyChangesCheckBox);
            options.Children.Add(new TextBlock
            {
                Text = "显示尺寸：",
                VerticalAlignment = VerticalAlignment.Center
            });
            options.Children.Add(_sizeBox);
            options.Children.Add(_summary);
            Grid.SetRow(options, 1);
            root.Children.Add(options);

            var tabs = new TabControl
            {
                Margin = new Thickness(0, 2, 0, 0),
                Background = Brushes.Transparent,
                BorderBrush = Brushes.Transparent,
                HorizontalContentAlignment = HorizontalAlignment.Stretch,
                VerticalContentAlignment = VerticalAlignment.Stretch
            };
            tabs.Items.Add(new TabItem
            {
                Header = "原版（旧）",
                Content = CreateScrollViewer(_originalPanel)
            });
            tabs.Items.Add(new TabItem
            {
                Header = "新版（当前）",
                Content = CreateScrollViewer(_currentPanel)
            });
            tabs.Items.Add(new TabItem
            {
                Header = "并排对比",
                Content = CreateScrollViewer(_sideBySidePanel)
            });
            tabs.SelectedIndex = 2;
            Grid.SetRow(tabs, 2);
            root.Children.Add(tabs);

            Content = root;

            _onlyChangesCheckBox.Checked += OptionChanged;
            _onlyChangesCheckBox.Unchecked += OptionChanged;
            _sizeBox.SelectionChanged += SizeSelectionChanged;

            _ready = true;
            Rebuild();
        }

        static void LoadPack(
            JObject pack,
            IDictionary<int, string> types,
            ResourceDictionary sharedResources)
        {
            if (pack == null)
                return;

            var typeObject = pack["type"] as JObject;
            if (typeObject != null)
            {
                foreach (var property in typeObject.Properties())
                {
                    int id;
                    if (!int.TryParse(property.Name, NumberStyles.Integer,
                            CultureInfo.InvariantCulture, out id))
                        continue;

                    var value = property.Value as JValue;
                    if (value == null || value.Type != JTokenType.String)
                        continue;

                    types[id] = (string)value.Value;
                }
            }

            var sharedObject = pack["shared"] as JObject;
            if (sharedObject != null)
            {
                foreach (var property in sharedObject.Properties())
                {
                    var value = property.Value as JValue;
                    if (value == null || value.Type != JTokenType.String)
                        continue;

                    try
                    {
                        sharedResources[property.Name] = XamlReader.Parse((string)value.Value);
                    }
                    catch
                    {
                        // A broken shared resource only affects preview rendering;
                        // keep the rest of the comparison usable.
                    }
                }
            }
        }

        static ScrollViewer CreateScrollViewer(WrapPanel panel)
        {
            return new ScrollViewer
            {
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
                Content = panel
            };
        }

        void OptionChanged(object sender, RoutedEventArgs e)
        {
            if (_ready)
                Rebuild();
        }

        void SizeSelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_ready)
                Rebuild();
        }

        void Rebuild()
        {
            _originalPanel.Children.Clear();
            _currentPanel.Children.Clear();
            _sideBySidePanel.Children.Clear();

            var allIds = _originalTypes.Keys
                .Union(_currentTypes.Keys)
                .OrderBy(id => id)
                .ToList();
            var changedIds = allIds.Where(IsChanged).ToList();
            var displayedIds = _onlyChangesCheckBox.IsChecked == true ? changedIds : allIds;

            var size = 24;
            if (_sizeBox.SelectedIndex >= 0 && _sizeBox.SelectedIndex < PreviewSizes.Length)
                size = PreviewSizes[_sizeBox.SelectedIndex];

            foreach (var id in displayedIds)
            {
                _originalPanel.Children.Add(CreateSingleTile(id, false, size));
                _currentPanel.Children.Add(CreateSingleTile(id, true, size));
                _sideBySidePanel.Children.Add(CreatePairTile(id, size));
            }

            if (displayedIds.Count == 0)
            {
                var message = new TextBlock
                {
                    Text = "没有符合条件的图标。可以取消勾选“只显示有变化的图标”。",
                    Margin = new Thickness(8)
                };
                _originalPanel.Children.Add(message);
                _currentPanel.Children.Add(new TextBlock
                {
                    Text = "没有符合条件的图标。",
                    Margin = new Thickness(8)
                });
                _sideBySidePanel.Children.Add(new TextBlock
                {
                    Text = "没有符合条件的图标。",
                    Margin = new Thickness(8)
                });
            }

            _summary.Text = string.Format(CultureInfo.InvariantCulture,
                "原版 {0} 个 · 新版 {1} 个 · 当前显示 {2} 个（有变化 {3} 个）",
                _originalTypes.Count,
                _currentTypes.Count,
                displayedIds.Count,
                changedIds.Count);
        }

        bool IsChanged(int id)
        {
            string original;
            string current;
            var hasOriginal = _originalTypes.TryGetValue(id, out original);
            var hasCurrent = _currentTypes.TryGetValue(id, out current);

            if (hasOriginal != hasCurrent)
                return true;

            return hasOriginal && !string.Equals(original, current, StringComparison.Ordinal);
        }

        Border CreateSingleTile(int id, bool current, int size)
        {
            var stack = new StackPanel { Orientation = Orientation.Vertical };
            stack.Children.Add(CreateIconVisual(id, current, size));
            stack.Children.Add(new TextBlock
            {
                Text = "#" + id.ToString(CultureInfo.InvariantCulture),
                FontSize = 11,
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 2, 0, 0)
            });

            return CreateTileBorder(stack, size + 24);
        }

        Border CreatePairTile(int id, int size)
        {
            var root = new StackPanel { Orientation = Orientation.Vertical };
            var columns = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Center
            };

            columns.Children.Add(CreateComparisonColumn(
                "原版", CreateIconVisual(id, false, size), size + 8));
            columns.Children.Add(CreateComparisonColumn(
                "新版", CreateIconVisual(id, true, size), size + 8));

            root.Children.Add(columns);
            root.Children.Add(new TextBlock
            {
                Text = "#" + id.ToString(CultureInfo.InvariantCulture),
                FontSize = 11,
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 2, 0, 0)
            });

            return CreateTileBorder(root, (size + 8) * 2 + 24);
        }

        static StackPanel CreateComparisonColumn(
            string caption,
            FrameworkElement icon,
            double width)
        {
            var column = new StackPanel
            {
                Orientation = Orientation.Vertical,
                Width = width,
                HorizontalAlignment = HorizontalAlignment.Center
            };
            column.Children.Add(new TextBlock
            {
                Text = caption,
                FontSize = 10,
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 0, 0, 2)
            });

            icon.HorizontalAlignment = HorizontalAlignment.Center;
            column.Children.Add(icon);
            return column;
        }

        Border CreateTileBorder(UIElement content, double width)
        {
            var border = new Border
            {
                Width = width,
                Margin = new Thickness(4),
                Padding = new Thickness(6, 4, 6, 4),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(2),
                Child = content
            };
            border.SetResourceReference(Border.BorderBrushProperty, "HighlightBorderBrushKey");
            return border;
        }

        FrameworkElement CreateIconVisual(int id, bool current, int size)
        {
            var types = current ? _currentTypes : _originalTypes;
            if (!types.ContainsKey(id))
                return CreatePlaceholder("?", size, null);

            ControlTemplate template;
            if (TryGetTemplate(id, current, out template))
            {
                return new ContentControl
                {
                    Width = size,
                    Height = size,
                    Template = template,
                    Focusable = false,
                    IsTabStop = false,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center
                };
            }

            var errors = current ? _currentErrors : _originalErrors;
            string error;
            errors.TryGetValue(id, out error);
            return CreatePlaceholder("!", size, error);
        }

        bool TryGetTemplate(int id, bool current, out ControlTemplate template)
        {
            template = null;

            var types = current ? _currentTypes : _originalTypes;
            string xaml;
            if (!types.TryGetValue(id, out xaml))
                return false;

            var cache = current ? _currentTemplates : _originalTemplates;
            if (cache.TryGetValue(id, out template))
                return true;

            var errors = current ? _currentErrors : _originalErrors;
            if (errors.ContainsKey(id))
                return false;

            try
            {
                var markup = "<ControlTemplate xmlns=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation\">" +
                             xaml + "</ControlTemplate>";
                var parsed = XamlReader.Parse(markup) as ControlTemplate;
                if (parsed == null)
                {
                    errors[id] = "The XAML did not produce a ControlTemplate.";
                    return false;
                }

                parsed.Resources = current ? _currentShared : _originalShared;
                cache[id] = parsed;
                template = parsed;
                return true;
            }
            catch (Exception exception)
            {
                errors[id] = exception.Message;
                return false;
            }
        }

        static FrameworkElement CreatePlaceholder(string text, int size, string tooltip)
        {
            var textBlock = new TextBlock
            {
                Text = text,
                FontSize = Math.Max(12, size * 0.65),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            if (!string.IsNullOrEmpty(tooltip))
                textBlock.ToolTip = tooltip;

            var grid = new Grid
            {
                Width = size,
                Height = size,
                Children = { textBlock }
            };
            return grid;
        }
    }
}
