using System;
using System.Collections.Generic;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;

namespace Sakuno.KanColle.Amatsukaze.Plugin.SortieReconLog
{
    /// <summary>
    /// A distinguishable inline containing the whole reconnaissance suffix. It
    /// remembers its source title so Old content can be removed even after the
    /// title view has been detached from a window.
    /// </summary>
    public sealed class ReconSummaryInline : InlineUIContainer
    {
        public string Signature { get; set; }

        public TextBlock Owner { get; set; }
    }

    /// <summary>
    /// ING's Sortie.xaml cannot be extended by a legacy plugin directly, so the
    /// suffix is added to the already-rendered title TextBlock. The target is
    /// deliberately narrow:
    ///   SortieInfo branch
    ///     -&gt; horizontal StackPanel whose DataContext is MapInfo
    ///          -&gt; its first TextBlock child (the 6-3 (...) title line).
    /// The map ID in the status bar and the map-gauge header do not satisfy this
    /// structure, so they are left alone.
    /// </summary>
    public static class SortieTitleOverlay
    {
        const string SortieInfoTypeName = "Sakuno.KanColle.Amatsukaze.Game.Models.SortieInfo";
        const string MapInfoTypeName = "Sakuno.KanColle.Amatsukaze.Game.Models.MapInfo";
        const string MaterialIconTypeName = "Sakuno.KanColle.Amatsukaze.Controls.MaterialIcon";

        static readonly List<ReconSummaryInline> ActiveInlines = new List<ReconSummaryInline>();

        static Type s_MaterialIconType;
        static PropertyInfo s_MaterialIconTypeProperty;
        static bool s_MaterialIconTypeResolved;

        public static void ApplyContent(ReconSummaryContent content)
        {
            if (content == null || content.Groups == null || content.Groups.Count == 0)
            {
                ClearSummary();
                return;
            }

            foreach (var title in FindTitleTextBlocks())
                ApplyToTitle(title, content);
        }

        public static void ApplyContent(DependencyObject root, ReconSummaryContent content)
        {
            if (root == null)
                return;

            if (content == null || content.Groups == null || content.Groups.Count == 0)
            {
                ClearSummary(root);
                return;
            }

            foreach (var title in FindTitleTextBlocks(root))
                ApplyToTitle(title, content);
        }

        public static void ClearSummary()
        {
            ClearTitles(FindTitleTextBlocks());

            if (ActiveInlines.Count == 0)
                return;

            // Some title views may not be attached to a window anymore; remove
            // their inline directly through the remembered owner.
            var remaining = new List<ReconSummaryInline>(ActiveInlines);
            ActiveInlines.Clear();

            foreach (var inline in remaining)
                RemoveInline(inline);
        }

        public static void ClearSummary(DependencyObject root)
        {
            if (root == null)
                return;

            ClearTitles(FindTitleTextBlocks(root));
        }

        public static List<TextBlock> FindTitleTextBlocks()
        {
            var results = new List<TextBlock>();
            var application = Application.Current;
            if (application == null)
                return results;

            foreach (Window window in application.Windows)
            {
                try
                {
                    FindTitleTextBlocksCore(window, false, false, results);
                }
                catch
                {
                    // A window can be closing while the periodic refresh runs.
                }
            }

            return results;
        }

        public static List<TextBlock> FindTitleTextBlocks(DependencyObject root)
        {
            var results = new List<TextBlock>();
            FindTitleTextBlocksCore(root, false, false, results);
            return results;
        }

        static void ApplyToTitle(TextBlock title, ReconSummaryContent content)
        {
            var existing = FindSummaryInlines(title);
            if (existing.Count == 1 &&
                !string.IsNullOrEmpty(existing[0].Signature) &&
                string.Equals(existing[0].Signature, content.Signature, StringComparison.Ordinal))
            {
                return;
            }

            RemoveSummaryInlines(title);

            var inline = BuildInline(content);
            inline.Owner = title;
            title.Inlines.Add(inline);
            ActiveInlines.Add(inline);
        }

        static ReconSummaryInline BuildInline(ReconSummaryContent content)
        {
            var panel = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                VerticalAlignment = VerticalAlignment.Center,
            };

            panel.Children.Add(CreateText(content.Label));

            for (var groupIndex = 0; groupIndex < content.Groups.Count; groupIndex++)
            {
                if (groupIndex > 0)
                    panel.Children.Add(CreateText(" / "));

                var group = content.Groups[groupIndex];
                if (group == null || group.Items == null)
                    continue;

                for (var itemIndex = 0; itemIndex < group.Items.Count; itemIndex++)
                {
                    if (itemIndex > 0)
                        panel.Children.Add(CreateText("、"));

                    AddReward(panel, group.Items[itemIndex]);
                }
            }

            return new ReconSummaryInline
            {
                Signature = content.Signature,
                Child = panel,
                BaselineAlignment = BaselineAlignment.Center,
            };
        }

        static void AddReward(StackPanel panel, ReconSummaryItem item)
        {
            if (item == null)
                return;

            var icon = CreateMaterialIcon(item);
            if (icon != null)
            {
                panel.Children.Add(icon);
                panel.Children.Add(CreateText("×" + item.Quantity));
                return;
            }

            var name = string.IsNullOrEmpty(item.Name)
                ? (string.IsNullOrEmpty(item.IconKey) ? "?" : item.IconKey)
                : item.Name;

            panel.Children.Add(CreateText(name + "×" + item.Quantity));
        }

        static TextBlock CreateText(string text)
        {
            return new TextBlock
            {
                Text = text,
                VerticalAlignment = VerticalAlignment.Center,
            };
        }

        static FrameworkElement CreateMaterialIcon(ReconSummaryItem item)
        {
            if (item == null || string.IsNullOrEmpty(item.IconKey))
                return null;

            EnsureMaterialIconType();
            if (s_MaterialIconType == null || s_MaterialIconTypeProperty == null)
                return null;

            try
            {
                var material = Enum.Parse(s_MaterialIconTypeProperty.PropertyType, item.IconKey, false);
                var icon = (FrameworkElement)Activator.CreateInstance(s_MaterialIconType);

                s_MaterialIconTypeProperty.SetValue(icon, material, null);
                icon.Width = 16;
                icon.Height = 16;
                icon.Margin = new Thickness(0, 0, 1, 0);
                icon.VerticalAlignment = VerticalAlignment.Center;
                icon.ToolTip = item.Name;

                return icon;
            }
            catch
            {
                return null;
            }
        }

        static void EnsureMaterialIconType()
        {
            if (s_MaterialIconTypeResolved)
                return;

            s_MaterialIconTypeResolved = true;

            var type = FindMaterialIconType();
            if (type == null)
                return;

            var property = type.GetProperty("Type", BindingFlags.Public | BindingFlags.Instance);
            if (property == null)
                return;

            s_MaterialIconType = type;
            s_MaterialIconTypeProperty = property;
        }

        static Type FindMaterialIconType()
        {
            Type type = null;

            try
            {
                var entryAssembly = Assembly.GetEntryAssembly();
                if (entryAssembly != null)
                    type = entryAssembly.GetType(MaterialIconTypeName, false);
            }
            catch
            {
            }

            if (type != null)
                return type;

            try
            {
                type = Type.GetType(MaterialIconTypeName + ", HeavenlyWind", false);
            }
            catch
            {
            }

            if (type != null)
                return type;

            foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                try
                {
                    type = assembly.GetType(MaterialIconTypeName, false);
                    if (type != null)
                        return type;
                }
                catch
                {
                }
            }

            return null;
        }

        static List<ReconSummaryInline> FindSummaryInlines(TextBlock title)
        {
            var results = new List<ReconSummaryInline>();
            foreach (var inline in title.Inlines)
            {
                var summary = inline as ReconSummaryInline;
                if (summary != null)
                    results.Add(summary);
            }

            return results;
        }

        static void RemoveSummaryInlines(TextBlock title)
        {
            var inlines = FindSummaryInlines(title);
            foreach (var inline in inlines)
                RemoveInline(inline);
        }

        static void RemoveInline(ReconSummaryInline inline)
        {
            var owner = inline.Owner;
            if (owner != null && owner.Inlines.Contains(inline))
                owner.Inlines.Remove(inline);

            ActiveInlines.Remove(inline);
            inline.Owner = null;
        }

        static void ClearTitles(IEnumerable<TextBlock> titles)
        {
            foreach (var title in titles)
                RemoveSummaryInlines(title);
        }

        static void FindTitleTextBlocksCore(DependencyObject node, bool inSortieInfo, bool insideTextBlock, List<TextBlock> results)
        {
            if (node == null)
                return;

            var frameworkElement = node as FrameworkElement;
            if (frameworkElement != null && IsType(frameworkElement.DataContext, SortieInfoTypeName))
                inSortieInfo = true;

            var textBlock = node as TextBlock;
            if (textBlock != null && !insideTextBlock && inSortieInfo && IsSortieTitle(textBlock))
                results.Add(textBlock);

            // InlineUIContainer children are visual descendants of their
            // TextBlock. They inherit MapInfo/MapInfo structure too, and the
            // title suffix's own label TextBlock would otherwise look exactly
            // like another map title and trigger recursive appending.
            var childrenAreInsideTextBlock = insideTextBlock || textBlock != null;

            var childCount = VisualTreeHelper.GetChildrenCount(node);
            for (var i = 0; i < childCount; i++)
            {
                var child = VisualTreeHelper.GetChild(node, i);
                FindTitleTextBlocksCore(child, inSortieInfo, childrenAreInsideTextBlock, results);
            }
        }

        static bool IsSortieTitle(TextBlock textBlock)
        {
            if (!IsType(textBlock.DataContext, MapInfoTypeName))
                return false;

            var parent = VisualTreeHelper.GetParent(textBlock) as StackPanel;
            if (parent == null || !IsType(parent.DataContext, MapInfoTypeName))
                return false;

            // The map header StackPanel contains the title first, then optional
            // gauge/HP TextBlocks. Only the first TextBlock is the title line.
            var childCount = VisualTreeHelper.GetChildrenCount(parent);
            for (var i = 0; i < childCount; i++)
            {
                var firstTextBlock = VisualTreeHelper.GetChild(parent, i) as TextBlock;
                if (firstTextBlock != null)
                    return ReferenceEquals(firstTextBlock, textBlock);
            }

            return false;
        }

        static bool IsType(object value, string fullTypeName)
        {
            return value != null &&
                string.Equals(value.GetType().FullName, fullTypeName, StringComparison.Ordinal);
        }
    }
}
