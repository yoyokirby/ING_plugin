using Fiddler;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Text;

namespace Sakuno.KanColle.Amatsukaze.Plugin.QuestEnhance
{
    /// <summary>
    /// Rewrites questlist responses at the Fiddler proxy layer before the
    /// browser/game and ING's parser consume them. It removes blocked top-level
    /// api_no entries from api_list/api_c_list, and (independently of whether
    /// blocking is enabled) applies BasicString replacements to api_detail
    /// descriptions only. Nested "api_no" values (for example reward selection
    /// IDs) and api_title titles are left untouched.
    /// </summary>
    internal static class QuestBlockProxyFilter
    {
        const string QuestListPath = "/kcsapi/api_get_member/questlist";

        static readonly object SubscriptionLock = new object();
        static bool s_Subscribed;

        internal static void Initialize()
        {
            lock (SubscriptionLock)
            {
                if (s_Subscribed)
                    return;

                s_Subscribed = true;
            }

            FiddlerApplication.BeforeRequest += OnBeforeRequest;
            FiddlerApplication.BeforeResponse += OnBeforeResponse;

            QuestEnhanceLog.Write("Quest block proxy filter hooks installed.");
        }

        static void OnBeforeRequest(Session session)
        {
            try
            {
                if (session != null && IsQuestListRequest(session))
                    session.bBufferResponse = true;
            }
            catch (Exception exception)
            {
                QuestEnhanceLog.Write("Quest block BeforeRequest failed: " + exception);
            }
        }

        static void OnBeforeResponse(Session session)
        {
            try
            {
                if (session == null)
                    return;

                ISet<int> blockedIDs = null;
                if (QuestBlockSettings.Instance.IsFilterActive)
                    blockedIDs = new HashSet<int>(QuestBlockSettings.Instance.GetIDsSnapshot());

                var descriptionReplacer = QuestTextRuntime.Current;
                if ((blockedIDs == null || blockedIDs.Count == 0) && descriptionReplacer == null)
                    return;

                int removedFromList;
                int removedFromCList;
                int replacedDescriptions;
                if (!TryProcessResponse(
                    session,
                    blockedIDs,
                    descriptionReplacer,
                    out removedFromList,
                    out removedFromCList,
                    out replacedDescriptions))
                {
                    return;
                }

                if (removedFromList > 0 || removedFromCList > 0)
                {
                    QuestEnhanceLog.Write(
                        "Filtered questlist response: removed " + removedFromList +
                        " from api_list, " + removedFromCList + " from api_c_list.");
                }

                if (replacedDescriptions > 0)
                {
                    QuestEnhanceLog.Write(
                        "Replaced quest descriptions in questlist response: " + replacedDescriptions);
                }
            }
            catch (Exception exception)
            {
                QuestEnhanceLog.Write("Quest block/text BeforeResponse failed: " + exception);
            }
        }

        internal static bool IsQuestListRequest(Session session)
        {
            if (session == null)
                return false;

            var path = session.PathAndQuery;
            if (string.IsNullOrEmpty(path))
                return false;

            var queryIndex = path.IndexOf('?');
            if (queryIndex >= 0)
                path = path.Substring(0, queryIndex);

            return string.Equals(path, QuestListPath, StringComparison.OrdinalIgnoreCase);
        }

        internal static bool TryFilterResponse(
            Session session,
            bool enabled,
            ISet<int> blockedIDs,
            out int removedFromList,
            out int removedFromCList)
        {
            removedFromList = 0;
            removedFromCList = 0;

            if (!enabled || blockedIDs == null || blockedIDs.Count == 0)
                return false;

            int replacedDescriptions;
            return TryProcessResponse(
                session,
                blockedIDs,
                null,
                out removedFromList,
                out removedFromCList,
                out replacedDescriptions);
        }

        internal static bool TryProcessResponse(
            Session session,
            ISet<int> blockedIDs,
            QuestTextReplacer descriptionReplacer,
            out int removedFromList,
            out int removedFromCList,
            out int replacedDescriptions)
        {
            removedFromList = 0;
            removedFromCList = 0;
            replacedDescriptions = 0;

            if ((blockedIDs == null || blockedIDs.Count == 0) && descriptionReplacer == null)
                return false;

            if (session == null || !IsQuestListRequest(session) || session.responseCode != 200)
                return false;

            session.utilDecodeResponse();

            // Decode explicitly as UTF-8. Game API JSON is UTF-8, and Fiddler's
            // GetResponseBodyAsString may fall back to Latin-1 when the server
            // omitted a charset in Content-Type. Using Fiddler's default string
            // path there corrupts Japanese text into mojibake.
            var bodyBytes = session.responseBodyBytes;
            if (bodyBytes == null || bodyBytes.Length == 0)
                return false;

            var body = Encoding.UTF8.GetString(bodyBytes);

            var jsonStart = body.IndexOf('{');
            if (jsonStart < 0)
                return false;

            JObject root;
            try
            {
                root = JObject.Parse(body.Substring(jsonStart));
            }
            catch (Exception exception)
            {
                QuestEnhanceLog.Write("Unable to parse questlist response: " + exception.Message);
                return false;
            }

            var resultToken = root["api_result"];
            if (resultToken == null || resultToken.ToString() != "1")
                return false;

            var apiData = root["api_data"] as JObject;
            if (apiData == null)
                return false;

            if (blockedIDs != null && blockedIDs.Count > 0)
            {
                removedFromList = FilterQuestArray(apiData["api_list"] as JArray, blockedIDs);
                removedFromCList = FilterQuestArray(apiData["api_c_list"] as JArray, blockedIDs);
            }

            if (descriptionReplacer != null)
            {
                replacedDescriptions =
                    ReplaceQuestDescriptions(apiData["api_list"] as JArray, descriptionReplacer) +
                    ReplaceQuestDescriptions(apiData["api_c_list"] as JArray, descriptionReplacer);
            }

            if (removedFromList == 0 && removedFromCList == 0 && replacedDescriptions == 0)
                return false;

            // Keep the rewritten body ASCII-only, as the original game server
            // does. This makes the result independent of the response charset:
            // packet viewers, the game and ING all decode \uXXXX escapes safely.
            var serializerSettings = new JsonSerializerSettings
            {
                StringEscapeHandling = StringEscapeHandling.EscapeNonAscii,
            };
            var newBody = body.Substring(0, jsonStart) +
                          JsonConvert.SerializeObject(root, Formatting.None, serializerSettings);
            session.utilSetResponseBody(newBody);
            return true;
        }

        static int FilterQuestArray(JArray array, ISet<int> blockedIDs)
        {
            if (array == null)
                return 0;

            var removed = 0;

            for (var i = array.Count - 1; i >= 0; i--)
            {
                var item = array[i] as JObject;
                if (item == null)
                    continue;

                int questID;
                if (!TryReadQuestID(item["api_no"], out questID) || !blockedIDs.Contains(questID))
                    continue;

                array.RemoveAt(i);
                removed++;
            }

            return removed;
        }

        static int ReplaceQuestDescriptions(JArray array, QuestTextReplacer replacer)
        {
            if (array == null)
                return 0;

            var replacedCount = 0;
            foreach (var token in array)
            {
                var item = token as JObject;
                if (item == null)
                    continue;

                var detailToken = item["api_detail"];
                if (detailToken == null || detailToken.Type != JTokenType.String)
                    continue;

                int category;
                if (!TryReadQuestID(item["api_category"], out category))
                    continue;

                var original = (string)detailToken;
                var replaced = replacer.ReplaceForApiDescription(original, category);
                if (string.Equals(original, replaced, StringComparison.Ordinal))
                    continue;

                // Only api_detail is rewritten. The user explicitly asked that
                // game-page titles stay untouched.
                item["api_detail"] = replaced;
                replacedCount++;
            }

            return replacedCount;
        }

        static bool TryReadQuestID(JToken token, out int questID)
        {
            questID = 0;
            if (token == null)
                return false;

            if (token.Type == JTokenType.Integer)
            {
                questID = token.Value<int>();
                return true;
            }

            if (token.Type == JTokenType.String)
                return int.TryParse((string)token, System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out questID);

            return false;
        }
    }
}
