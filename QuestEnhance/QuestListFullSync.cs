using Newtonsoft.Json.Linq;
using Sakuno.KanColle.Amatsukaze.Game;
using Sakuno.KanColle.Amatsukaze.Game.Models.Raw;
using Sakuno.KanColle.Amatsukaze.Game.Parsers;
using Sakuno.KanColle.Amatsukaze.Game.Services;
using System;
using System.Collections.Generic;
using System.Globalization;

namespace Sakuno.KanColle.Amatsukaze.Plugin.QuestEnhance
{
    /// <summary>
    /// ING's QuestListParser only adds/updates quests and never removes IDs that
    /// disappear from a response. For requests with api_tab_id=0 the questlist
    /// response is the complete list, so that response is authoritative.
    /// This hook clears QuestManager.Table just before ING parses such a
    /// response; the parser then fills it with exactly the quests in that
    /// response. Responses for individual tabs (api_tab_id != 0) are filtered
    /// subsets and keep ING's original merge behavior.
    /// </summary>
    internal static class QuestListFullSync
    {
        const string QuestListApi = "api_get_member/questlist";
        const string TabIDParameterName = "api_tab_id";

        static IDisposable s_Subscription;

        internal static void Initialize()
        {
            if (s_Subscription != null)
                return;

            s_Subscription = ApiService.SubscribeOnlyOnBeforeProcessStarted(QuestListApi, OnQuestListBeforeProcessStarted);
            QuestEnhanceLog.Write("Full quest-list sync hook installed.");
        }

        internal static bool IsFullQuestList(IDictionary<string, string> parameters)
        {
            if (parameters == null)
                return false;

            string value = null;
            foreach (var parameter in parameters)
            {
                if (string.Equals(parameter.Key, TabIDParameterName, StringComparison.OrdinalIgnoreCase))
                {
                    value = parameter.Value;
                    break;
                }
            }

            if (string.IsNullOrEmpty(value))
                return false;

            int tabID;
            return int.TryParse(
                value.Trim(),
                NumberStyles.Integer,
                CultureInfo.InvariantCulture,
                out tabID) && tabID == 0;
        }

        internal static bool TryReplaceForFullList(
            IDictionary<string, string> parameters,
            RawQuestList rawData,
            QuestManager questManager)
        {
            if (!IsFullQuestList(parameters) || questManager == null)
                return false;

            // api_list is the authoritative field. Do not clear on a
            // malformed response that ING's parser would reject anyway.
            if (rawData == null || rawData.QuestsJson == null || rawData.QuestsJson.Type != JTokenType.Array)
                return false;

            QuestResetService.ClearQuestTable(questManager);
            return true;
        }

        static void OnQuestListBeforeProcessStarted(ApiInfo info)
        {
            try
            {
                if (info == null)
                    return;

                var game = KanColleGame.Current;
                var questManager = game != null && game.Port != null ? game.Port.Quests : null;
                var rawData = info.Data as RawQuestList;

                // Compensate for ING 1.17 not knowing newer api_category
                // values before its parser creates Quest objects.
                QuestListCategoryNormalizer.NormalizeForIng(rawData);

                if (TryReplaceForFullList(info.Parameters, rawData, questManager))
                    QuestEnhanceLog.Write("Full quest list (api_tab_id=0): replaced the quest table before ING's parser.");
            }
            catch (Exception exception)
            {
                QuestEnhanceLog.Write("Full quest-list sync failed: " + exception);
            }
        }
    }
}
