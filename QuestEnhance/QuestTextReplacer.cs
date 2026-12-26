using Newtonsoft.Json.Linq;
using Sakuno.KanColle.Amatsukaze.Game.Models;
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace Sakuno.KanColle.Amatsukaze.Plugin.QuestEnhance
{
    /// <summary>
    /// Keyword replacer for BasicString.json. Entries whose replacement values
    /// contain "远征"/"遠征" are the expedition section (between the //远征 and
    /// //任务描述 comments in Kanxy's file); all other entries are the sortie
    /// map-name and sortie-description sections. The result is applied to quest
    /// descriptions only; titles are never rewritten by this class. Longest keys
    /// are replaced first so that overlapping names such as
    /// 鎮守府近海航路 / 鎮守府近海 resolve correctly.
    /// </summary>
    internal sealed class QuestTextReplacer
    {
        readonly List<KeyValuePair<string, string>> _sortie =
            new List<KeyValuePair<string, string>>();
        readonly List<KeyValuePair<string, string>> _expedition =
            new List<KeyValuePair<string, string>>();

        internal static QuestTextReplacer LoadFile(string path)
        {
            return LoadText(File.ReadAllText(path, Encoding.UTF8));
        }

        internal static QuestTextReplacer LoadText(string text)
        {
            var result = new QuestTextReplacer();
            if (string.IsNullOrEmpty(text))
                return result;

            var stripped = StripFullLineComments(text);
            var root = JObject.Parse(stripped);
            var replacements = root["替换名"] as JObject;
            if (replacements == null)
                return result;

            foreach (var property in replacements.Properties())
            {
                var value = property.Value as JValue;
                if (value == null || value.Type != JTokenType.String)
                    continue;

                var replacement = value.Value == null ? string.Empty : value.Value.ToString();
                var key = property.Name;
                if (string.IsNullOrEmpty(key))
                    continue;

                var pair = new KeyValuePair<string, string>(key, replacement);
                if (replacement.IndexOf("远征", StringComparison.Ordinal) >= 0 ||
                    replacement.IndexOf("遠征", StringComparison.Ordinal) >= 0)
                {
                    result._expedition.Add(pair);
                }
                else
                {
                    result._sortie.Add(pair);
                }
            }

            SortLongestFirst(result._sortie);
            SortLongestFirst(result._expedition);
            return result;
        }

        internal string ReplaceForApiDescription(string text, int rawApiCategory)
        {
            var category = QuestCategoryRules.FromRawApiCategory(rawApiCategory);
            return Replace(text, category);
        }

        internal string Replace(string text, QuestCategory category)
        {
            if (string.IsNullOrEmpty(text))
                return text;

            List<KeyValuePair<string, string>> rules;
            if (QuestCategoryRules.IsSortie(category))
                rules = _sortie;
            else if (QuestCategoryRules.IsExpedition(category))
                rules = _expedition;
            else
                return text;

            var result = text;
            for (var i = 0; i < rules.Count; i++)
            {
                var key = rules[i].Key;
                if (key.Length == 0)
                    continue;

                if (result.IndexOf(key, StringComparison.Ordinal) >= 0)
                    result = result.Replace(key, rules[i].Value);
            }

            return result;
        }

        static string StripFullLineComments(string text)
        {
            var builder = new StringBuilder(text.Length);
            using (var reader = new StringReader(text))
            {
                string line;
                while ((line = reader.ReadLine()) != null)
                {
                    if (line.TrimStart().StartsWith("//", StringComparison.Ordinal))
                        continue;

                    builder.AppendLine(line);
                }
            }

            return builder.ToString();
        }

        static void SortLongestFirst(List<KeyValuePair<string, string>> list)
        {
            list.Sort(delegate(KeyValuePair<string, string> a, KeyValuePair<string, string> b)
            {
                var length = b.Key.Length.CompareTo(a.Key.Length);
                if (length != 0)
                    return length;

                return string.CompareOrdinal(a.Key, b.Key);
            });
        }
    }
}
