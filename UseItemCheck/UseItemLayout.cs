using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text;

namespace Sakuno.KanColle.Amatsukaze.Plugin.UseItemCheck
{
    internal sealed class UseItemLayout
    {
        const string EmbeddedResourceName = "UseItemCheck.item_positions.json";
        const int DefaultLimitedColumns = 5;

        internal int[][] StandardRows = new int[0][];
        internal int[][] ExpandedRows = new int[0][];
        internal int[] LimitedIDs = new int[0];
        internal int LimitedColumns = DefaultLimitedColumns;
        internal string Warning;

        internal static string DefaultPath
        {
            get
            {
                var directory = Path.GetDirectoryName(typeof(UseItemCheckPlugin).Assembly.Location);
                if (string.IsNullOrEmpty(directory))
                    directory = AppDomain.CurrentDomain.BaseDirectory;
                return Path.Combine(directory, "item_positions.json");
            }
        }

        internal static UseItemLayout Load()
        {
            var path = DefaultPath;
            string warning = null;

            if (File.Exists(path))
            {
                try
                {
                    var layout = Parse(File.ReadAllText(path, Encoding.UTF8));
                    layout.Warning = null;
                    return layout;
                }
                catch (Exception exception)
                {
                    warning = "item_positions.json 读取失败，已使用内置默认布局：" + exception.Message;
                    UseItemCheckLog.WriteOnce("layout-file-error", "Loading item_positions.json failed: " + exception);
                }
            }
            else
            {
                warning = "未找到 item_positions.json，已使用内置默认布局。";
                UseItemCheckLog.WriteOnce("layout-file-missing", "item_positions.json was not found next to the plugin DLL.");
            }

            try
            {
                var fallback = LoadEmbedded();
                fallback.Warning = warning;
                return fallback;
            }
            catch (Exception exception)
            {
                UseItemCheckLog.WriteOnce("layout-embedded-error", "Loading embedded default item_positions.json failed: " + exception);
                var empty = new UseItemLayout();
                empty.Warning = warning + " 内置默认布局也无法读取：" + exception.Message;
                return empty;
            }
        }

        internal static UseItemLayout LoadEmbedded()
        {
            var assembly = typeof(UseItemCheckPlugin).Assembly;
            using (var stream = assembly.GetManifestResourceStream(EmbeddedResourceName))
            {
                if (stream == null)
                    throw new InvalidOperationException("Embedded resource not found: " + EmbeddedResourceName);
                using (var reader = new StreamReader(stream, Encoding.UTF8))
                    return Parse(reader.ReadToEnd());
            }
        }

        internal static UseItemLayout Parse(string json)
        {
            var root = JObject.Parse(json);
            var layout = new UseItemLayout();
            layout.StandardRows = ParseGrid(root["standard"], "standard");
            layout.ExpandedRows = ParseGrid(root["expanded"], "expanded");
            layout.LimitedIDs = ParseLimited(root["limited"]);
            layout.LimitedColumns = ParseLimitedColumns(root["limitedColumns"]);
            return layout;
        }

        static int[][] ParseGrid(JToken token, string name)
        {
            var rows = token as JArray;
            if (rows == null || rows.Count == 0)
                throw new FormatException(name + " 必须是非空的二维数字数组。");

            var result = new int[rows.Count][];
            var width = -1;
            for (var rowIndex = 0; rowIndex < rows.Count; rowIndex++)
            {
                var row = rows[rowIndex] as JArray;
                if (row == null || row.Count == 0)
                    throw new FormatException(name + "[" + rowIndex.ToString(CultureInfo.InvariantCulture) + "] 必须是非空数组。");
                if (width < 0)
                    width = row.Count;
                else if (row.Count != width)
                    throw new FormatException(name + " 的每一行必须有相同的列数。");

                var ids = new int[row.Count];
                for (var columnIndex = 0; columnIndex < row.Count; columnIndex++)
                {
                    ids[columnIndex] = ParseID(
                        row[columnIndex],
                        name + "[" + rowIndex.ToString(CultureInfo.InvariantCulture) + "][" +
                        columnIndex.ToString(CultureInfo.InvariantCulture) + "]");
                }
                result[rowIndex] = ids;
            }

            return result;
        }

        static int[] ParseLimited(JToken token)
        {
            var values = token as JArray;
            if (values == null)
                throw new FormatException("limited 必须是数字数组。");

            var ids = new List<int>();
            for (var i = 0; i < values.Count; i++)
            {
                var id = ParseID(values[i], "limited[" + i.ToString(CultureInfo.InvariantCulture) + "]");
                if (id > 0)
                    ids.Add(id);
            }
            return ids.ToArray();
        }

        static int ParseLimitedColumns(JToken token)
        {
            if (token == null || token.Type == JTokenType.Null)
                return DefaultLimitedColumns;

            if (token.Type != JTokenType.Integer)
                throw new FormatException("limitedColumns 必须是 1 到 12 的整数。");

            var value = token.Value<int>();
            if (value < 1 || value > 12)
                throw new FormatException("limitedColumns 必须是 1 到 12 的整数。");
            return value;
        }

        static int ParseID(JToken token, string label)
        {
            if (token == null || token.Type == JTokenType.Null)
                return 0;

            var value = 0;
            if (token.Type == JTokenType.Integer)
            {
                value = token.Value<int>();
            }
            else if (token.Type == JTokenType.String)
            {
                if (!int.TryParse(token.Value<string>(), NumberStyles.Integer, CultureInfo.InvariantCulture, out value))
                    throw new FormatException(label + " 不是有效的数字 ID。");
            }
            else
            {
                throw new FormatException(label + " 必须是数字 ID 或 0。");
            }

            if (value < 0)
                throw new FormatException(label + " 不能是负数。");
            return value;
        }

        internal string GetSignature()
        {
            var builder = new StringBuilder();
            AppendGrid(builder, StandardRows);
            builder.Append("|");
            AppendGrid(builder, ExpandedRows);
            builder.Append("|limited=");
            for (var i = 0; i < LimitedIDs.Length; i++)
            {
                if (i > 0)
                    builder.Append(',');
                builder.Append(LimitedIDs[i].ToString(CultureInfo.InvariantCulture));
            }
            builder.Append("|columns=").Append(LimitedColumns.ToString(CultureInfo.InvariantCulture));
            builder.Append("|warning=").Append(Warning ?? string.Empty);
            return builder.ToString();
        }

        static void AppendGrid(StringBuilder builder, int[][] rows)
        {
            for (var r = 0; r < rows.Length; r++)
            {
                if (r > 0)
                    builder.Append(';');
                for (var c = 0; c < rows[r].Length; c++)
                {
                    if (c > 0)
                        builder.Append(',');
                    builder.Append(rows[r][c].ToString(CultureInfo.InvariantCulture));
                }
            }
        }
    }
}
