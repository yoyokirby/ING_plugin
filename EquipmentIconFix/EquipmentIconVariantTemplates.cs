using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Sakuno.KanColle.Amatsukaze.Plugin.EquipmentIconFix
{
    /// <summary>
    /// Builds assignment-conditioned icon templates without referencing any
    /// plugin-specific CLR type from XAML, so the generated icon data remains
    /// valid even if the plugin is later removed.
    ///
    /// The generated controls keep the normal EquipmentIcon DataContext. The
    /// known DataContext paths used by ING's EquipmentIcon bindings are
    /// covered so the same icon id can resolve to different equipment.
    /// </summary>
    public static class EquipmentIconVariantTemplateBuilder
    {
        public const string DefaultStartMarker = "<!--EquipmentIconFixDefaultStart-->";
        public const string DefaultEndMarker = "<!--EquipmentIconFixDefaultEnd-->";
        public const string WaterBomberTypeName = "SeaplaneBomber";

        /// <summary>
        /// DataContext paths used by ING for equipment type (api_type[2], api3).
        /// </summary>
        public static readonly string[] EquipmentTypePaths =
        {
            "Type",
            "Info.Type",
            "Equipment.Info.Type",
            "Equipment.Type",
            "Plane.Info.Type"
        };

        /// <summary>
        /// DataContext paths used by ING for the equipment master id.
        /// </summary>
        public static readonly string[] EquipmentIdPaths =
        {
            "ID",
            "Info.ID",
            "Equipment.Info.ID",
            "Equipment.ID",
            "Plane.Info.ID"
        };

        /// <summary>
        /// Equipment with api4 (icon) 10 and api3 (type) 11 is a seaplane bomber.
        /// api4 alone cannot distinguish it from a seaplane scout because both
        /// use icon id 10.
        /// </summary>
        public static string BuildWaterBomber(string defaultTemplate, string variantTemplate)
        {
            var conditions = new List<KeyValuePair<string, string>>();
            foreach (var path in EquipmentTypePaths)
                conditions.Add(new KeyValuePair<string, string>(path, WaterBomberTypeName));

            return Build(defaultTemplate, variantTemplate, conditions);
        }

        /// <summary>
        /// A few equipment of icon 17 are depth charges rather than depth
        /// charge projectors. The game's api_type data cannot distinguish them;
        /// only a local master-id list can.
        /// </summary>
        public static string BuildDepthCharge(
            string defaultTemplate,
            string variantTemplate,
            IEnumerable<int> equipmentIds)
        {
            if (equipmentIds == null)
                return Build(defaultTemplate, variantTemplate, new List<KeyValuePair<string, string>>());

            var conditions = new List<KeyValuePair<string, string>>();
            foreach (var id in equipmentIds)
            {
                var value = id.ToString(CultureInfo.InvariantCulture);
                foreach (var path in EquipmentIdPaths)
                    conditions.Add(new KeyValuePair<string, string>(path, value));
            }

            return Build(defaultTemplate, variantTemplate, conditions);
        }

        /// <summary>
        /// Recovers the original default visual from a template previously
        /// produced by this builder. This avoids wrapping the same icon again
        /// on every plugin startup.
        /// </summary>
        public static string ExtractDefaultTemplate(string template)
        {
            if (string.IsNullOrEmpty(template))
                return null;

            var start = template.IndexOf(DefaultStartMarker, StringComparison.Ordinal);
            if (start < 0)
                return null;

            start += DefaultStartMarker.Length;
            var end = template.IndexOf(DefaultEndMarker, start, StringComparison.Ordinal);
            if (end < 0)
                return null;

            return template.Substring(start, end - start);
        }

        static string Build(
            string defaultTemplate,
            string variantTemplate,
            IList<KeyValuePair<string, string>> conditions)
        {
            if (defaultTemplate == null)
                throw new ArgumentNullException("defaultTemplate");
            if (variantTemplate == null)
                throw new ArgumentNullException("variantTemplate");

            var sb = new StringBuilder();
            sb.Append("<ContentControl xmlns=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation\" xmlns:x=\"http://schemas.microsoft.com/winfx/2006/xaml\">\r\n");
            sb.Append("  <ContentControl.Resources>\r\n");
            sb.Append("    <ControlTemplate x:Key=\"EquipmentIconFixDefaultIcon\">");
            sb.Append(DefaultStartMarker);
            sb.Append(defaultTemplate);
            sb.Append(DefaultEndMarker);
            sb.Append("</ControlTemplate>\r\n");
            sb.Append("    <ControlTemplate x:Key=\"EquipmentIconFixVariantIcon\">");
            sb.Append(variantTemplate);
            sb.Append("</ControlTemplate>\r\n");
            sb.Append("  </ContentControl.Resources>\r\n");
            sb.Append("  <ContentControl.Style>\r\n");
            sb.Append("    <Style TargetType=\"{x:Type ContentControl}\">\r\n");
            sb.Append("      <Setter Property=\"Template\" Value=\"{StaticResource EquipmentIconFixDefaultIcon}\" />\r\n");
            sb.Append("      <Style.Triggers>\r\n");

            for (var i = 0; i < conditions.Count; i++)
            {
                var condition = conditions[i];
                sb.Append("        <DataTrigger Binding=\"{Binding ");
                sb.Append(EscapeAttribute(condition.Key));
                sb.Append(", StringFormat={}{0}}\" Value=\"");
                sb.Append(EscapeAttribute(condition.Value));
                sb.Append("\">\r\n");
                sb.Append("          <Setter Property=\"Template\" Value=\"{StaticResource EquipmentIconFixVariantIcon}\" />\r\n");
                sb.Append("        </DataTrigger>\r\n");
            }

            sb.Append("      </Style.Triggers>\r\n");
            sb.Append("    </Style>\r\n");
            sb.Append("  </ContentControl.Style>\r\n");
            sb.Append("</ContentControl>");
            return sb.ToString();
        }

        static string EscapeAttribute(string value)
        {
            if (string.IsNullOrEmpty(value))
                return string.Empty;

            return value
                .Replace("&", "&amp;")
                .Replace("<", "&lt;")
                .Replace(">", "&gt;")
                .Replace("\"", "&quot;");
        }
    }
}
