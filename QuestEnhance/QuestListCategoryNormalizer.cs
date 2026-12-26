using Newtonsoft.Json.Linq;
using Sakuno.KanColle.Amatsukaze.Game.Models;
using Sakuno.KanColle.Amatsukaze.Game.Models.Raw;
using System.Collections.Generic;

namespace Sakuno.KanColle.Amatsukaze.Plugin.QuestEnhance
{
    /// <summary>
    /// ING 1.17's QuestCategory enum only knows categories through Sortie3 (=9),
    /// and its category color converter does not handle every newer variant.
    /// Newer game questlist responses can contain categories beyond that range;
    /// ING then shows no sortie color and QuestEnhance previously skipped those
    /// quests. Normalize sortie categories (Sortie2/Sortie3 and newer values)
    /// to Sortie in the RawQuestList just before ING's parser builds the Quest
    /// objects. The browser response is not changed by this class.
    /// </summary>
    internal static class QuestListCategoryNormalizer
    {
        static readonly object LogLock = new object();
        static readonly HashSet<int> LoggedCategories = new HashSet<int>();

        internal static int NormalizeForIng(RawQuestList rawData)
        {
            if (rawData == null)
                return 0;

            var array = rawData.QuestsJson as JArray;
            if (array == null)
                return 0;

            var mappedCount = 0;
            var mappedCategories = new HashSet<int>();

            foreach (var token in array)
            {
                var quest = token as JObject;
                if (quest == null)
                    continue;

                int category;
                if (!TryReadInt(quest["api_category"], out category) ||
                    category <= (int)QuestCategory.Modernization)
                {
                    continue;
                }

                quest["api_category"] = QuestCategoryRules.MapSortieVariantCategoryForIng(category);
                mappedCategories.Add(category);
                mappedCount++;
            }

            if (mappedCount == 0)
                return 0;

            // Log each mapped category only once per plugin session so a page
            // switch does not flood the log.
            foreach (var category in mappedCategories)
            {
                var shouldLog = false;
                lock (LogLock)
                    shouldLog = LoggedCategories.Add(category);

                if (shouldLog)
                    QuestEnhanceLog.Write("Mapped quest category " + category + " to Sortie for ING.");
            }

            return mappedCount;
        }

        static bool TryReadInt(JToken token, out int value)
        {
            value = 0;
            if (token == null)
                return false;

            if (token.Type == JTokenType.Integer)
            {
                value = token.Value<int>();
                return true;
            }

            if (token.Type == JTokenType.String)
                return int.TryParse(
                    (string)token,
                    System.Globalization.NumberStyles.Integer,
                    System.Globalization.CultureInfo.InvariantCulture,
                    out value);

            return false;
        }
    }
}
