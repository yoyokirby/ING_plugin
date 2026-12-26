using Sakuno.KanColle.Amatsukaze.Game.Models;

namespace Sakuno.KanColle.Amatsukaze.Plugin.QuestEnhance
{
    /// <summary>
    /// ING 1.17's QuestCategory enum stops at Sortie3 (=9). The game can add
    /// newer category values without ING being updated; those were not recognized
    /// by ING's sortie red marker and were skipped by QuestEnhance. Treat known
    /// sortie categories (including Sortie2/Sortie3 and any newer values) as
    /// sortie everywhere in this plugin.
    /// </summary>
    internal static class QuestCategoryRules
    {
        internal static bool IsSortie(QuestCategory category)
        {
            var value = (int)category;
            return value == (int)QuestCategory.Sortie || value > (int)QuestCategory.Modernization;
        }

        internal static bool IsPractice(QuestCategory category)
        {
            return category == QuestCategory.Practice;
        }

        internal static bool IsExpedition(QuestCategory category)
        {
            return category == QuestCategory.Expedition;
        }

        internal static int MapSortieVariantCategoryForIng(int rawCategory)
        {
            // ING's parser/UI knows Sortie (=2) and Sortie2 (=8) but not every
            // newer sortie variant. Normalize all categories beyond the
            // non-sortie range (Modernization = 7) to Sortie.
            return rawCategory > (int)QuestCategory.Modernization
                ? (int)QuestCategory.Sortie
                : rawCategory;
        }

        internal static QuestCategory FromRawApiCategory(int rawCategory)
        {
            if (rawCategory == (int)QuestCategory.Expedition)
                return QuestCategory.Expedition;

            if (rawCategory == (int)QuestCategory.Practice)
                return QuestCategory.Practice;

            if (rawCategory == (int)QuestCategory.Sortie ||
                rawCategory > (int)QuestCategory.Modernization)
            {
                return QuestCategory.Sortie;
            }

            return (QuestCategory)rawCategory;
        }
    }
}
