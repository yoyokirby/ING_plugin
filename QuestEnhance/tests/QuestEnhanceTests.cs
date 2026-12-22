using Fiddler;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Sakuno;
using Sakuno.KanColle.Amatsukaze.Extensibility;
using Sakuno.KanColle.Amatsukaze.Game;
using Sakuno.KanColle.Amatsukaze.Game.Models;
using Sakuno.KanColle.Amatsukaze.Game.Models.Raw;
using Sakuno.KanColle.Amatsukaze.Plugin.QuestEnhance;
using System;
using System.Collections.Generic;
using System.ComponentModel.Composition;
using System.ComponentModel.Composition.Hosting;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Reflection;
using System.Runtime.Serialization;
using System.Text;

namespace QuestEnhanceTests
{
    internal sealed class Program
    {
        [ImportMany]
        public IEnumerable<Lazy<IPlugin, IPluginMetadata>> Plugins { get; set; }

        [ImportMany]
        public IEnumerable<Lazy<IToolPane, IPluginMetadata>> ToolPanes { get; set; }

        static int _failures;

        [STAThread]
        static void Main()
        {
            Run("MefExportsAndMetadata", MefExportsAndMetadata);
            Run("DetectsFullQuestListRequests", DetectsFullQuestListRequests);
            Run("ReplacesQuestTableOnlyForValidFullList", ReplacesQuestTableOnlyForValidFullList);
            Run("FiltersBlockedQuestIDsInQuestListResponse", FiltersBlockedQuestIDsInQuestListResponse);
            Run("FiltersCompressedQuestListResponse", FiltersCompressedQuestListResponse);
            Run("PreservesNonAsciiTextWithoutResponseCharset", PreservesNonAsciiTextWithoutResponseCharset);
            Run("ParsesBlockedQuestIDList", ParsesBlockedQuestIDList);
            Run("FiltersBlockedAndDummyQuestViewModels", FiltersBlockedAndDummyQuestViewModels);
            Run("CreatesSettingsPage", CreatesSettingsPage);

            Console.WriteLine("failures=" + _failures);
            Environment.ExitCode = _failures == 0 ? 0 : 1;
        }

        static void Run(string name, Action test)
        {
            try
            {
                test();
                Console.WriteLine("PASS " + name);
            }
            catch (Exception exception)
            {
                _failures++;
                Console.WriteLine("FAIL " + name + ": " + exception);
            }
        }

        static void Assert(bool condition, string message)
        {
            if (!condition)
                throw new Exception(message);
        }

        static void MefExportsAndMetadata()
        {
            var catalog = new AssemblyCatalog(typeof(QuestEnhancePlugin).Assembly);
            using (var container = new CompositionContainer(catalog))
            {
                var host = new Program();
                container.ComposeParts(host);

                var plugin = host.Plugins.FirstOrDefault();
                Assert(plugin != null, "MEF did not export IPlugin.");
                Assert(
                    plugin.Metadata.Name == "QuestEnhance" &&
                    plugin.Metadata.Version == "1.2.1" &&
                    plugin.Metadata.Guid == "BF3EA48F-F5E7-480A-8FFA-9187F728BBA7",
                    "Unexpected IPlugin metadata.");

                var toolPane = host.ToolPanes.FirstOrDefault();
                Assert(toolPane != null, "MEF did not export IToolPane.");
                Assert(toolPane.Metadata.Name == "QuestEnhance", "Unexpected IToolPane metadata.");
                Assert(toolPane.Value.Name == "设置屏蔽任务列表", "Unexpected Tools button label.");
                Assert(toolPane.Value.View != null, "The tool pane view is missing.");
            }
        }

        static void DetectsFullQuestListRequests()
        {
            Assert(IsFullQuestList("api_tab_id", "0"), "api_tab_id=0 should be the full list.");
            Assert(IsFullQuestList("api_tab_id", "00"), "api_tab_id=00 should be the full list.");
            Assert(IsFullQuestList("API_TAB_ID", "0"), "The parameter name should be matched case-insensitively.");
            Assert(!IsFullQuestList("api_tab_id", "1"), "api_tab_id=1 is a filtered list.");
            Assert(!IsFullQuestList("api_tab_id", "4"), "api_tab_id=4 is a filtered list.");
            Assert(!IsFullQuestList("api_tab_id", "not-a-number"), "A non-numeric tab id is not a full list.");
            Assert(!IsFullQuestList(null, null), "Missing parameters are not a full list.");
            Assert(!IsFullQuestList("other", "0"), "Other parameters must not be mistaken for api_tab_id.");
        }

        static bool IsFullQuestList(string key, string value)
        {
            var parameters = key == null ? null : new Dictionary<string, string> { { key, value } };
            return QuestListFullSync.IsFullQuestList(parameters);
        }

        static void ReplacesQuestTableOnlyForValidFullList()
        {
            // Avoid QuestManager's constructor because it subscribes to the API
            // services. The replacement path only uses its Table property.
            var manager = (QuestManager)FormatterServices.GetUninitializedObject(typeof(QuestManager));
            var table = new IDTable<Quest>();
            typeof(QuestManager)
                .GetField("<Table>k__BackingField", BindingFlags.Instance | BindingFlags.NonPublic)
                .SetValue(manager, table);
            AddQuest(table, 101);

            var fullListParameters = new Dictionary<string, string> { { "api_tab_id", "0" } };
            var validRawList = new RawQuestList { QuestsJson = new JArray() };

            Assert(
                QuestListFullSync.TryReplaceForFullList(fullListParameters, validRawList, manager),
                "A valid full-list response was not accepted.");
            Assert(table.Count == 0, "The old quest table was not cleared for a full list.");

            AddQuest(table, 102);
            Assert(
                !QuestListFullSync.TryReplaceForFullList(
                    new Dictionary<string, string> { { "api_tab_id", "1" } },
                    validRawList,
                    manager),
                "A filtered tab response was treated as a full list.");
            Assert(table.Count == 1, "A filtered tab response cleared the quest table.");

            Assert(
                !QuestListFullSync.TryReplaceForFullList(
                    fullListParameters,
                    new RawQuestList(),
                    manager),
                "A full-list request without an api_list array cleared the quest table.");
            Assert(table.Count == 1, "A malformed response cleared the quest table.");
        }

        static void AddQuest(IDTable<Quest> table, int id)
        {
            var raw = new RawQuest
            {
                ID = id,
                Name = "Quest " + id,
                State = QuestState.Active,
            };
            var quest = (Quest)Activator.CreateInstance(
                typeof(Quest),
                BindingFlags.Instance | BindingFlags.NonPublic,
                null,
                new object[] { raw },
                null);
            table.GetType()
                .GetMethod("Add", BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(table, new object[] { quest });
        }

        static void FiltersBlockedQuestIDsInQuestListResponse()
        {
            var root = new JObject
            {
                { "api_result", 1 },
                { "api_result_msg", "ok" },
                {
                    "api_data",
                    new JObject
                    {
                        { "api_count", 3 },
                        { "api_page_count", 1 },
                        { "api_disp_page", 1 },
                        {
                            "api_list",
                            new JArray
                            {
                                new JObject { { "api_no", 101 }, { "api_state", 2 }, { "api_title", "A" } },
                                new JObject
                                {
                                    { "api_no", 102 },
                                    { "api_state", 2 },
                                    { "api_title", "B" },
                                    {
                                        "api_select_rewards",
                                        new JArray
                                        {
                                            new JObject { { "api_no", 101 }, { "api_kind", 1 } },
                                        }
                                    },
                                },
                                new JObject { { "api_no", 103 }, { "api_state", 1 }, { "api_title", "C" } },
                            }
                        },
                        { "api_exec_count", 2 },
                        { "api_exec_type", 0 },
                        {
                            "api_c_list",
                            new JArray
                            {
                                new JObject { { "api_no", 101 }, { "api_state", 2 } },
                                new JObject { { "api_no", 102 }, { "api_state", 2 } },
                            }
                        },
                    }
                },
            };
            var originalBody = "svdata=" + root.ToString(Formatting.None);
            var session = MakeQuestListSession(originalBody);

            int removedList;
            int removedCList;
            var filtered = QuestBlockProxyFilter.TryFilterResponse(
                session,
                true,
                new HashSet<int> { 101 },
                out removedList,
                out removedCList);

            Assert(filtered, "The blocked quest ID was not filtered.");
            Assert(removedList == 1, "Expected one quest to be removed from api_list.");
            Assert(removedCList == 1, "Expected one quest to be removed from api_c_list.");

            var newBody = session.GetResponseBodyAsString();
            Assert(newBody.StartsWith("svdata=", StringComparison.Ordinal), "The svdata prefix was lost.");
            var newRoot = JObject.Parse(newBody.Substring("svdata=".Length));
            var apiList = (JArray)newRoot["api_data"]["api_list"];
            var apiCList = (JArray)newRoot["api_data"]["api_c_list"];
            Assert(apiList.Count == 2, "api_list should keep the unblocked quests.");
            Assert(apiList.All(r => (string)r["api_no"] != "101"), "Blocked quest 101 remains in api_list.");
            Assert(apiCList.Count == 1, "api_c_list should lose the blocked quest.");
            Assert((string)apiCList[0]["api_no"] == "102", "api_c_list contains an unexpected quest.");
            Assert(
                apiList[0]["api_select_rewards"] != null &&
                (string)apiList[0]["api_select_rewards"][0]["api_no"] == "101",
                "Nested reward api_no was incorrectly filtered.");
            Assert((int)newRoot["api_data"]["api_count"] == 3, "api_count should not be changed by the filter.");
            Assert((int)newRoot["api_data"]["api_exec_count"] == 2, "api_exec_count should not be changed by the filter.");

            var disabledSession = MakeQuestListSession(originalBody);
            Assert(
                !QuestBlockProxyFilter.TryFilterResponse(
                    disabledSession,
                    false,
                    new HashSet<int> { 101 },
                    out removedList,
                    out removedCList),
                "A disabled filter modified the response.");
            Assert(disabledSession.GetResponseBodyAsString() == originalBody, "A disabled filter changed the body.");

            var otherSession = MakeSession(
                "203.104.209.7",
                "/kcsapi/api_get_member/rank",
                "api_token=x&api_verno=1",
                originalBody);
            Assert(
                !QuestBlockProxyFilter.TryFilterResponse(
                    otherSession,
                    true,
                    new HashSet<int> { 101 },
                    out removedList,
                    out removedCList),
                "A non-questlist response was filtered.");
            Assert(otherSession.GetResponseBodyAsString() == originalBody, "A non-questlist body was modified.");

            var noMatchSession = MakeQuestListSession(originalBody);
            Assert(
                !QuestBlockProxyFilter.TryFilterResponse(
                    noMatchSession,
                    true,
                    new HashSet<int> { 999 },
                    out removedList,
                    out removedCList),
                "A response without blocked IDs was considered modified.");
            Assert(noMatchSession.GetResponseBodyAsString() == originalBody, "A no-op filter changed the body.");
        }

        static Session MakeQuestListSession(string responseBody)
        {
            return MakeSession(
                "203.104.209.7",
                "/kcsapi/api_get_member/questlist",
                "api_token=secret&api_verno=1&api_tab_id=0",
                responseBody);
        }

        static Session MakeSession(string host, string path, string requestBody, string responseBody)
        {
            return MakeSession(host, path, requestBody, responseBody, false);
        }

        static Session MakeSession(
            string host,
            string path,
            string requestBody,
            string responseBody,
            bool gzipResponse,
            string contentType = "text/plain; charset=utf-8")
        {
            var requestBytes = Encoding.UTF8.GetBytes(requestBody);
            var responseBytes = Encoding.UTF8.GetBytes(responseBody);
            var responseEncodingHeader = string.Empty;

            if (gzipResponse)
            {
                using (var buffer = new MemoryStream())
                {
                    using (var gzip = new GZipStream(buffer, CompressionMode.Compress, true))
                        gzip.Write(responseBytes, 0, responseBytes.Length);

                    responseBytes = buffer.ToArray();
                }

                responseEncodingHeader = "Content-Encoding: gzip\r\n";
            }

            var request = "POST " + path + " HTTP/1.1\r\nHost: " + host +
                          "\r\nConnection: close\r\nContent-Type: application/x-www-form-urlencoded\r\nContent-Length: " +
                          requestBytes.Length + "\r\n\r\n" + requestBody;
            var response = "HTTP/1.1 200 OK\r\nContent-Type: " + contentType + "\r\n" +
                           responseEncodingHeader +
                           "Content-Length: " +
                           responseBytes.Length + "\r\nConnection: close\r\n\r\n";
            var responseHeaderBytes = Encoding.ASCII.GetBytes(response);
            var fullResponse = new byte[responseHeaderBytes.Length + responseBytes.Length];
            Buffer.BlockCopy(responseHeaderBytes, 0, fullResponse, 0, responseHeaderBytes.Length);
            Buffer.BlockCopy(responseBytes, 0, fullResponse, responseHeaderBytes.Length, responseBytes.Length);
            return new Session(Encoding.UTF8.GetBytes(request), fullResponse);
        }

        static void FiltersCompressedQuestListResponse()
        {
            var body =
                "svdata={\"api_result\":1,\"api_data\":{\"api_count\":2,\"api_exec_count\":1," +
                "\"api_list\":[{\"api_no\":101,\"api_state\":2},{\"api_no\":102,\"api_state\":1}]," +
                "\"api_c_list\":[{\"api_no\":101,\"api_state\":2}]}}";
            var session = MakeSession(
                "203.104.209.7",
                "/kcsapi/api_get_member/questlist",
                "api_token=secret&api_verno=1&api_tab_id=0",
                body,
                true);

            int removedList;
            int removedCList;
            var filtered = QuestBlockProxyFilter.TryFilterResponse(
                session,
                true,
                new HashSet<int> { 101 },
                out removedList,
                out removedCList);

            Assert(filtered, "The compressed response was not filtered.");
            Assert(removedList == 1 && removedCList == 1, "Unexpected removal counts for the compressed response.");
            var modifiedBody = session.GetResponseBodyAsString();
            Assert(modifiedBody.IndexOf("\"api_no\":101", StringComparison.Ordinal) < 0,
                "Blocked quest 101 remains in the compressed response.");
            Assert(
                string.IsNullOrEmpty(session.oResponse["Content-Encoding"]) ||
                string.Equals(session.oResponse["Content-Encoding"], "identity", StringComparison.OrdinalIgnoreCase),
                "The response is still marked as compressed after rewriting: " + session.oResponse["Content-Encoding"]);
            Assert(
                session.oResponse["Content-Length"] == Encoding.UTF8.GetByteCount(modifiedBody).ToString(),
                "Content-Length was not updated after rewriting the response.");
        }

        static void PreservesNonAsciiTextWithoutResponseCharset()
        {
            var root = new JObject
            {
                { "api_result", 1 },
                { "api_result_msg", "成功" },
                {
                    "api_data",
                    new JObject
                    {
                        { "api_count", 2 },
                        { "api_exec_count", 1 },
                        {
                            "api_list",
                            new JArray
                            {
                                new JObject { { "api_no", 101 }, { "api_state", 2 }, { "api_title", "任務A" } },
                                new JObject { { "api_no", 102 }, { "api_state", 1 }, { "api_title", "任務B" } },
                            }
                        },
                    }
                },
            };
            var originalBody = "svdata=" + root.ToString(Formatting.None);
            var session = MakeSession(
                "203.104.209.7",
                "/kcsapi/api_get_member/questlist",
                "api_token=secret&api_verno=1&api_tab_id=0",
                originalBody,
                false,
                "text/plain");

            int removedList;
            int removedCList;
            Assert(
                QuestBlockProxyFilter.TryFilterResponse(
                    session,
                    true,
                    new HashSet<int> { 101 },
                    out removedList,
                    out removedCList),
                "The response with non-ASCII text was not filtered.");

            var bodyBytes = session.responseBodyBytes;
            Assert(bodyBytes.All(b => b < 0x80), "The rewritten response should be ASCII-only.");
            var parsed = JObject.Parse(Encoding.UTF8.GetString(bodyBytes).Substring("svdata=".Length));
            Assert((string)parsed["api_result_msg"] == "成功", "api_result_msg was corrupted.");
            Assert((string)parsed["api_data"]["api_list"][0]["api_title"] == "任務B", "The quest title was corrupted.");
        }

        static void ParsesBlockedQuestIDList()
        {
            var ids = QuestBlockSettings.ParseIDs("101, 102;103 104,102,abc,-5,0, 0005");
            Assert(
                ids.SequenceEqual(new[] { 5, 101, 102, 103, 104 }),
                "Unexpected parsed quest ID list.");
            Assert(
                QuestBlockSettings.FormatIDs(new[] { 103, 101, 102 }) == "101,102,103",
                "The quest ID list is not persisted in sorted form.");
        }

        static void FiltersBlockedAndDummyQuestViewModels()
        {
            var viewModel = new FakeQuestsViewModel();
            var overview = new FakeOverview();

            QuestBlockDisplay.ApplyFilter(viewModel, overview, new[] { 101 });

            Assert(
                viewModel.All.Select(q => q.ID).SequenceEqual(new[] { 102, 103 }),
                "The All list was not filtered correctly.");
            Assert(
                viewModel.Active.Select(q => q.ID).SequenceEqual(new[] { 102, 103 }),
                "The Active list did not remove the blocked quest and dummy placeholder.");
            Assert(
                viewModel.Daily.Select(q => q.ID).SequenceEqual(new[] { 102, 104 }),
                "The Daily list was not filtered correctly.");
            Assert(
                ReferenceEquals(overview.ActiveQuests, viewModel.Active),
                "Overview.ActiveQuests does not point at the filtered Active list.");
        }

        static void CreatesSettingsPage()
        {
            var page = new QuestEnhanceToolPane();
            Assert(page.Content != null, "The settings page has no content.");
        }

        sealed class FakeQuest
        {
            public int ID { get; set; }
        }

        sealed class FakeQuestsViewModel : ModelBase
        {
            public FakeQuest[] All { get; private set; }
            public FakeQuest[] Daily { get; private set; }
            public FakeQuest[] Weekly { get; private set; }
            public FakeQuest[] Monthly { get; private set; }
            public FakeQuest[] Once { get; private set; }
            public FakeQuest[] Others { get; private set; }
            public FakeQuest[] Active { get; private set; }

            public FakeQuestsViewModel()
            {
                All = new FakeQuest[] { Quest(101), Quest(102), Quest(103) };
                Daily = new FakeQuest[] { Quest(101), Quest(102), Quest(104) };
                Weekly = new FakeQuest[] { Quest(102) };
                Monthly = new FakeQuest[] { Quest(103) };
                Once = new FakeQuest[] { Quest(104) };
                Others = new FakeQuest[] { Quest(105) };
                Active = new FakeQuest[] { Quest(101), Quest(102), Quest(-1), Quest(103) };
            }

            static FakeQuest Quest(int id)
            {
                return new FakeQuest { ID = id };
            }
        }

        sealed class FakeOverview
        {
            public object ActiveQuests { get; private set; }
        }
    }
}
