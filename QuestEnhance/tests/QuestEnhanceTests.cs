using Fiddler;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Sakuno;
using Sakuno.KanColle.Amatsukaze;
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
using System.Windows;
using System.Windows.Controls;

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
            Run("UpdatesQuestRequirementsFromKanxyDirectory", UpdatesQuestRequirementsFromKanxyDirectory);
            Run("CreatesSettingsPage", CreatesSettingsPage);
            Run("FeatureSwitchesDefaultOff", FeatureSwitchesDefaultOff);
            Run("ResolvesQuestShipNames", ResolvesQuestShipNames);
            Run("ParsesAndEvaluatesQuestRequirements", ParsesAndEvaluatesQuestRequirements);
            Run("AppliesBasicStringSections", AppliesBasicStringSections);
            Run("WritesEmbeddedQuestData", WritesEmbeddedQuestData);
            Run("GeneratesAndReloadsMissingQuestRequirements", GeneratesAndReloadsMissingQuestRequirements);
            Run("NormalizesNewSortieCategoriesForIng", NormalizesNewSortieCategoriesForIng);
            Run("ReplacesGamePageDescriptionsOnly", ReplacesGamePageDescriptionsOnly);
            Run("AppliesQuestTextOverlay", AppliesQuestTextOverlay);
            Run("ParsesQuestTitlesFromKanxyCsv", ParsesQuestTitlesFromKanxyCsv);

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
                    plugin.Metadata.Version == "1.4.3" &&
                    plugin.Metadata.Guid == "BF3EA48F-F5E7-480A-8FFA-9187F728BBA7",
                    "Unexpected IPlugin metadata.");

                var toolPane = host.ToolPanes.FirstOrDefault();
                Assert(toolPane != null, "MEF did not export IToolPane.");
                Assert(toolPane.Metadata.Name == "QuestEnhance", "Unexpected IToolPane metadata.");
                Assert(toolPane.Value.Name == "任务插件设置", "Unexpected Tools button label.");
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

        static void UpdatesQuestRequirementsFromKanxyDirectory()
        {
            var root = CreateTestDataDirectory();
            try
            {
                var target = Path.Combine(root, "plugin", "QuestRequirements.json");
                Directory.CreateDirectory(Path.GetDirectoryName(target));
                File.WriteAllText(target, "old content", new UTF8Encoding(false));

                var sourceDirectory = Path.Combine(root, "kanxy");
                Directory.CreateDirectory(sourceDirectory);
                var source = Path.Combine(sourceDirectory, "QuestRequirements.json");
                File.WriteAllText(source, "[{\"ID\":1}]", new UTF8Encoding(false));

                var result = QuestKanxySynchronizer.Update(sourceDirectory, target);
                Assert(result.Success, "Direct Kanxy directory sync should succeed: " + result.Message);
                Assert(File.ReadAllText(target, Encoding.UTF8) == "[{\"ID\":1}]",
                    "Target QuestRequirements.json was not replaced.");
                Assert(result.Directory == sourceDirectory, "Kanxy directory was not reported.");

                var fallbackDirectory = Path.Combine(root, "kanxy-files");
                Directory.CreateDirectory(Path.Combine(fallbackDirectory, "Files"));
                File.WriteAllText(Path.Combine(fallbackDirectory, "Files", "QuestRequirements.json"),
                    "[{\"ID\":2}]", new UTF8Encoding(false));
                var fallback = QuestKanxySynchronizer.Update(fallbackDirectory, target);
                Assert(fallback.Success, "Files subdirectory fallback should succeed: " + fallback.Message);
                Assert(File.ReadAllText(target, Encoding.UTF8) == "[{\"ID\":2}]",
                    "Fallback source was not copied.");

                var directFile = QuestKanxySynchronizer.Update(
                    Path.Combine(fallbackDirectory, "Files", "QuestRequirements.json"), target);
                Assert(directFile.Success, "Direct QuestRequirements.json path should succeed: " + directFile.Message);

                var invalidDirectory = Path.Combine(root, "invalid");
                Directory.CreateDirectory(invalidDirectory);
                File.WriteAllText(Path.Combine(invalidDirectory, "QuestRequirements.json"), "not json",
                    new UTF8Encoding(false));
                File.WriteAllText(target, "keep", new UTF8Encoding(false));
                var invalid = QuestKanxySynchronizer.Update(invalidDirectory, target);
                Assert(!invalid.Success, "Invalid JSON should fail.");
                Assert(File.ReadAllText(target, Encoding.UTF8) == "keep",
                    "Invalid JSON must not overwrite the existing database.");

                var noIDsDirectory = Path.Combine(root, "no-ids");
                Directory.CreateDirectory(noIDsDirectory);
                File.WriteAllText(Path.Combine(noIDsDirectory, "QuestRequirements.json"), "[]",
                    new UTF8Encoding(false));
                var noIDs = QuestKanxySynchronizer.Update(noIDsDirectory, target);
                Assert(!noIDs.Success, "A requirements file without IDs should fail.");

                var missing = QuestKanxySynchronizer.Update(Path.Combine(root, "missing"), target);
                Assert(!missing.Success, "A missing Kanxy directory should fail.");

                var same = QuestKanxySynchronizer.Update(sourceDirectory, source);
                Assert(same.Success, "Source equal to target should still reload: " + same.Message);
            }
            finally
            {
                DeleteTestDataDirectory(root);
            }
        }

        static void ParsesQuestTitlesFromKanxyCsv()
        {
            const string csv =
                "\uFEFF#内部ID,wikiID,任务名,更新日期\r\n" +
                "101,\"A1\",\"はじめての「編成」！\",\"2013/4/23\"\r\n" +
                "102,\"A2\",\"a,b \"\"quoted\"\" title\",\"2013/4/23\"\r\n" +
                "103,\"A3\",\"line one\r\nline two\",\"2013/4/23\"\r\n" +
                "not-an-id,\"A4\",\"ignored\"\r\n";

            var titles = QuestTitleStore.ParseCsv(csv);
            Assert(titles.Count == 3, "Unexpected title row count: " + titles.Count);
            Assert(titles[101] == "はじめての「編成」！", "Basic Japanese title parse failed.");
            Assert(titles[102] == "a,b \"quoted\" title", "Quoted/comma title parse failed.");
            Assert(titles[103] == "line one\r\nline two", "Multiline title parse failed.");
            Assert(!titles.ContainsKey(0), "Invalid IDs must be skipped.");
        }

        static void CreatesSettingsPage()
        {
            var page = new QuestEnhanceToolPane();
            Assert(page.Content != null, "The settings page has no content.");
            Assert(ContainsText(page, "任务插件设置"), "The task plugin settings page title is missing.");
            Assert(ContainsText(page, "屏蔽任务"), "The blocking section title is missing.");
            Assert(ContainsText(page, "任务显示"), "The task display section title is missing.");
            Assert(ContainsText(page, "Kanxy 数据"), "The Kanxy section title is missing.");
            Assert(ContainsText(page, "任务状态"), "The task status section title is missing.");
            Assert(ContainsButton(page, "读取 QuestRequirements.json"),
                "The Kanxy QuestRequirements.json button is missing.");
            Assert(CountTextBoxes(page) >= 2, "The Kanxy directory input box is missing.");
            Assert(ContainsCheckBox(page, "启用文本替换（BasicString 任务描述）"),
                "The text replacement switch is missing.");
            Assert(ContainsCheckBox(page, "启用检查阵容（第一舰队任务编成）"),
                "The formation check switch is missing.");
            Assert(!ContainsText(page, "C:\\データ\\ソフト\\Kanxy"),
                "The machine-specific Kanxy example path is still present.");
            Assert(ContainsText(page, "D:\\Kanxy"), "The generic Kanxy example path is missing.");
        }

        static void FeatureSwitchesDefaultOff()
        {
            var page = new QuestEnhanceToolPane();
            var textSwitch = FindCheckBox(page, "启用文本替换（BasicString 任务描述）");
            var fleetSwitch = FindCheckBox(page, "启用检查阵容（第一舰队任务编成）");
            Assert(textSwitch != null, "The text replacement switch is missing.");
            Assert(fleetSwitch != null, "The formation check switch is missing.");
            Assert(textSwitch.IsChecked != true, "Text replacement should default to off.");
            Assert(fleetSwitch.IsChecked != true, "Formation check should default to off.");
        }

        static CheckBox FindCheckBox(DependencyObject root, string content)
        {
            if (root == null)
                return null;

            var checkBox = root as CheckBox;
            if (checkBox != null && string.Equals(checkBox.Content as string, content, StringComparison.Ordinal))
                return checkBox;

            foreach (var child in LogicalTreeHelper.GetChildren(root))
            {
                var dependencyObject = child as DependencyObject;
                if (dependencyObject != null)
                {
                    var found = FindCheckBox(dependencyObject, content);
                    if (found != null)
                        return found;
                }
            }
            return null;
        }

        static bool ContainsCheckBox(DependencyObject root, string content)
        {
            if (root == null)
                return false;

            var checkBox = root as CheckBox;
            if (checkBox != null && string.Equals(checkBox.Content as string, content, StringComparison.Ordinal))
                return true;

            foreach (var child in LogicalTreeHelper.GetChildren(root))
            {
                var dependencyObject = child as DependencyObject;
                if (dependencyObject != null && ContainsCheckBox(dependencyObject, content))
                    return true;
            }
            return false;
        }

        static bool ContainsText(DependencyObject root, string text)
        {
            if (root == null)
                return false;

            var block = root as TextBlock;
            if (block != null && block.Text != null &&
                block.Text.IndexOf(text, StringComparison.Ordinal) >= 0)
                return true;

            foreach (var child in LogicalTreeHelper.GetChildren(root))
            {
                var dependencyObject = child as DependencyObject;
                if (dependencyObject != null && ContainsText(dependencyObject, text))
                    return true;
            }
            return false;
        }

        static bool ContainsButton(DependencyObject root, string content)
        {
            if (root == null)
                return false;

            var button = root as Button;
            if (button != null && string.Equals(button.Content as string, content, StringComparison.Ordinal))
                return true;

            foreach (var child in LogicalTreeHelper.GetChildren(root))
            {
                var dependencyObject = child as DependencyObject;
                if (dependencyObject != null && ContainsButton(dependencyObject, content))
                    return true;
            }
            return false;
        }

        static int CountTextBoxes(DependencyObject root)
        {
            if (root == null)
                return 0;

            var count = root is TextBox ? 1 : 0;
            foreach (var child in LogicalTreeHelper.GetChildren(root))
            {
                var dependencyObject = child as DependencyObject;
                if (dependencyObject != null)
                    count += CountTextBoxes(dependencyObject);
            }
            return count;
        }

        static QuestShipMasterEntry QuestMaster(int id, string name, int type, int classType, int afterID)
        {
            return new QuestShipMasterEntry
            {
                ID = id,
                Name = name,
                ShipType = type,
                ClassType = classType,
                AfterID = afterID,
            };
        }

        static QuestShipCatalogue BuildTestCatalogue()
        {
            return new QuestShipCatalogue(new[]
            {
                QuestMaster(100, "時雨", 2, 23, 101),
                QuestMaster(101, "時雨改", 2, 23, 102),
                QuestMaster(102, "時雨改二", 2, 23, 103),
                QuestMaster(103, "時雨改三", 2, 23, 0),
                QuestMaster(300, "Fletcher", 2, 91, 301),
                QuestMaster(301, "Fletcher改", 2, 91, 302),
                QuestMaster(302, "Fletcher Mk.II", 2, 91, 0),
                QuestMaster(911, "大和改二", 9, 37, 916),
                QuestMaster(916, "大和改二重", 9, 37, 0),
            });
        }

        static QuestFleetShip FleetShip(int id, string name, int level, int type, int classType)
        {
            return new QuestFleetShip
            {
                ID = id,
                Name = name,
                Level = level,
                ShipType = type,
                ClassType = classType,
            };
        }

        static QuestRequirementEntry EntryFor(IList<QuestRequirementEntry> entries, int id)
        {
            return entries.FirstOrDefault(e => e.ID == id);
        }

        static IList<QuestRequirementEntry> EntriesFor(IList<QuestRequirementEntry> entries, int id)
        {
            return entries.Where(e => e.ID == id).ToList();
        }

        static string ReadEmbeddedResource(string name)
        {
            using (var stream = typeof(QuestEnhancePlugin).Assembly.GetManifestResourceStream(name))
            {
                Assert(stream != null, "Missing embedded resource: " + name);
                using (var reader = new StreamReader(stream, Encoding.UTF8, true))
                    return reader.ReadToEnd();
            }
        }

        static string CreateTestDataDirectory()
        {
            var root = Path.GetDirectoryName(typeof(Program).Assembly.Location);
            var directory = Path.Combine(root, "quest-test-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directory);
            return directory;
        }

        static void DeleteTestDataDirectory(string directory)
        {
            try
            {
                if (Directory.Exists(directory))
                    Directory.Delete(directory, true);
            }
            catch
            {
            }
        }

        static void ResolvesQuestShipNames()
        {
            var catalogue = BuildTestCatalogue();

            var shigure = catalogue.ResolveNameIds("時雨");
            Assert(shigure.Length == 4 &&
                   shigure.Contains(100) && shigure.Contains(101) &&
                   shigure.Contains(102) && shigure.Contains(103),
                "Base ship names should resolve to their whole remodel chain.");

            var shigureKai2 = catalogue.ResolveNameIds("時雨改二");
            Assert(shigureKai2.Length == 2 &&
                   shigureKai2.Contains(102) && shigureKai2.Contains(103),
                "A remodeled-name token should include its forward forms.");

            var yamatoKai2 = catalogue.ResolveNameIds("大和改二");
            Assert(yamatoKai2.Length == 1 && yamatoKai2[0] == 911,
                "Exact-only remodel forms must not expand to 大和改二重.");

            Assert(catalogue.ResolveNameIds("存在しない艦").Length == 0,
                "An unknown ship name should resolve to no IDs.");
        }

        static void ParsesAndEvaluatesQuestRequirements()
        {
            var catalogue = BuildTestCatalogue();
            var classData = QuestShipClassData.Instance;
            var json = JArray.Parse(@"
            [
              { ""ID"": 501, ""要求"": [
                  { ""舰"": [""時雨""], ""大于等于"": 2 },
                  { ""舰"": [""DD""], ""大于等于"": 1 },
                  { ""小于等于"": 5 }
              ]},
              { ""ID"": 502, ""要求"": [
                  { ""舰型"": [91], ""大于等于"": 1 },
                  { ""国籍"": [""美""], ""大于等于"": 2 }
              ]},
              { ""ID"": 503, ""要求"": [] },
              { ""ID"": 504, ""要求"": [
                  { ""舰"": [""Fletcher""], ""位置"": 1, ""大于等于"": 1 },
                  { ""舰"": [""DD""], ""等级"": 70, ""大于等于"": 1 }
              ]},
              { ""ID"": 505, ""要求"": null },
              { ""ID"": 506, ""要求"": [
                  { ""舰"": [""大和改二""], ""大于等于"": 1 }
              ]},
              { ""ID"": 506, ""要求"": [
                  { ""舰"": [""DD""], ""大于等于"": 1 }
              ]}
            ]");

            var entries = QuestRequirementParser.Parse(json, catalogue, classData);
            Assert(entries.Count == 7, "All requirement entries should be parsed.");

            var entry501 = EntryFor(entries, 501);
            Assert(entry501 != null && entry501.Groups.Count == 3, "Entry 501 should have three groups.");
            Assert(entry501.Groups[0].ShipIDs.Contains(100) &&
                   entry501.Groups[0].ShipIDs.Contains(101) &&
                   entry501.Groups[1].ShipTypes.Contains(2) &&
                   entry501.Groups[2].LessOrEqual == 5 &&
                   !entry501.Groups[2].HasFilter,
                "Requirement groups were not resolved like Kanxy's format.");

            var entry502 = EntryFor(entries, 502);
            Assert(entry502.Groups[0].ClassTypes.Contains(91) &&
                   entry502.Groups[1].CountryClassTypes.Contains(91),
                "Class/country requirements were not resolved.");

            var entry505 = EntryFor(entries, 505);
            Assert(!entry505.RequirementsProvided && entry505.IsUnconditional,
                "A null requirement array should be pending/unconditional as appropriate.");

            var passFleet = new List<QuestFleetShip>
            {
                FleetShip(100, "時雨", 50, 2, 23),
                FleetShip(101, "時雨改", 50, 2, 23),
                FleetShip(300, "Fletcher", 80, 2, 91),
                FleetShip(302, "Fletcher Mk.II", 80, 2, 91),
            };

            var entries501 = EntriesFor(entries, 501);
            var entries502 = EntriesFor(entries, 502);
            var entries503 = EntriesFor(entries, 503);
            var entries504 = EntriesFor(entries, 504);
            var entries506 = EntriesFor(entries, 506);

            Assert(QuestDisplayService.GetCompositionIcon(entries501, passFleet) == QuestDisplayService.PassPrefix,
                "Entry 501 should pass on the passing fleet.");
            Assert(QuestDisplayService.GetCompositionIcon(entries502, passFleet) == QuestDisplayService.PassPrefix,
                "Class/country entry 502 should pass on two US destroyers.");
            Assert(QuestDisplayService.GetCompositionIcon(entries503, null) == QuestDisplayService.PassPrefix,
                "An empty requirement list should always be marked as passing.");
            Assert(QuestDisplayService.GetCompositionIcon(entries506, passFleet) == QuestDisplayService.PassPrefix,
                "Alternative entries with the same ID should be ORed.");

            var noShigureFleet = new List<QuestFleetShip>
            {
                FleetShip(300, "Fletcher", 80, 2, 91),
                FleetShip(302, "Fletcher Mk.II", 80, 2, 91),
            };
            Assert(QuestDisplayService.GetCompositionIcon(entries501, noShigureFleet) == QuestDisplayService.FailPrefix,
                "Entry 501 should fail without enough 時雨 forms.");
            Assert(QuestDisplayService.GetCompositionIcon(entries501, null) == null,
                "A requirement that needs a fleet should not show an icon without fleet data.");

            var oneUsFleet = new List<QuestFleetShip>
            {
                FleetShip(300, "Fletcher", 80, 2, 91),
            };
            Assert(QuestDisplayService.GetCompositionIcon(entries502, oneUsFleet) == QuestDisplayService.FailPrefix,
                "Entry 502 should fail the two-US requirement with only one US ship.");

            var flagshipFleet = new List<QuestFleetShip>
            {
                FleetShip(300, "Fletcher", 80, 2, 91),
                FleetShip(100, "時雨", 80, 2, 23),
            };
            Assert(QuestDisplayService.GetCompositionIcon(entries504, flagshipFleet) == QuestDisplayService.PassPrefix,
                "Entry 504 should pass with a Fletcher flagship and a level-70 destroyer.");

            var wrongFlagshipFleet = new List<QuestFleetShip>
            {
                FleetShip(100, "時雨", 80, 2, 23),
                FleetShip(300, "Fletcher", 80, 2, 91),
            };
            Assert(QuestDisplayService.GetCompositionIcon(entries504, wrongFlagshipFleet) == QuestDisplayService.FailPrefix,
                "Entry 504 should enforce the flagship position.");

            var lowLevelFleet = new List<QuestFleetShip>
            {
                FleetShip(300, "Fletcher", 60, 2, 91),
                FleetShip(100, "時雨", 60, 2, 23),
            };
            Assert(QuestDisplayService.GetCompositionIcon(entries504, lowLevelFleet) == QuestDisplayService.FailPrefix,
                "Entry 504 should enforce the level requirement.");
        }

        static void AppliesBasicStringSections()
        {
            var text = ReadEmbeddedResource("QuestEnhance.BasicString.json");
            var replacer = QuestTextReplacer.LoadText(text);

            Assert(replacer.Replace("南西諸島沖に出撃せよ！", QuestCategory.Sortie) == "「1-2」に出撃せよ！",
                "Sortie map-name replacement failed.");
            Assert(replacer.Replace("鎮守府近海航路の安全確保を強化せよ！", QuestCategory.Sortie) == "「1-6」の安全確保を強化せよ！",
                "Overlapping map names should be replaced longest-first.");
            Assert(replacer.Replace("鎮守府正面海域の対潜哨戒を強化し、敵潜水艦を制圧せよ！", QuestCategory.Sortie) ==
                   "「1-5」の対潜哨戒を強化し、敵潜水艦を制圧せよ！",
                "Sortie description replacement failed.");
            Assert(replacer.Replace("練習航海", QuestCategory.Expedition) == "远征1",
                "Expedition-name replacement failed.");
            Assert(replacer.Replace("練習航海", QuestCategory.Sortie) == "練習航海" &&
                   replacer.Replace("南西諸島沖に出撃せよ！", QuestCategory.Expedition) == "南西諸島沖に出撃せよ！" &&
                   replacer.Replace("鎮守府正面海域の対潜哨戒を強化し", QuestCategory.Practice) == "鎮守府正面海域の対潜哨戒を強化し",
                "Sortie/expedition/practice replacement sections should not leak into each other.");
            Assert(replacer.Replace("鎮守府正面海域の対潜哨戒を強化し", (QuestCategory)10) ==
                   "「1-5」の対潜哨戒を強化し",
                "Newer sortie-category values should use the sortie replacement rules.");
        }

        static void WritesEmbeddedQuestData()
        {
            var directory = CreateTestDataDirectory();
            try
            {
                var files = new QuestDataFiles(directory);
                files.EnsureDefaults();

                Assert(File.Exists(files.RequirementsPath), "Default QuestRequirements.json was not written.");
                Assert(File.Exists(files.BasicStringPath), "Default BasicString.json was not written.");

                var requirementsText = File.ReadAllText(files.RequirementsPath, Encoding.UTF8);
                Assert(requirementsText.IndexOf("\"要求\"", StringComparison.Ordinal) >= 0,
                    "Embedded QuestRequirements.json is missing requirement entries.");
                var basicText = File.ReadAllText(files.BasicStringPath, Encoding.UTF8);
                Assert(basicText.IndexOf("替换名", StringComparison.Ordinal) >= 0,
                    "Embedded BasicString.json is missing the replacement map.");
            }
            finally
            {
                DeleteTestDataDirectory(directory);
            }
        }

        static void GeneratesAndReloadsMissingQuestRequirements()
        {
            var directory = CreateTestDataDirectory();
            try
            {
                var files = new QuestDataFiles(directory);
                var mainJson = @"[
                  { ""ID"": 501, ""要求"": [ { ""舰"": [""時雨""], ""大于等于"": 2 } ] },
                  { ""ID"": 503, ""要求"": [] }
                ]";
                File.WriteAllText(files.RequirementsPath, mainJson, new UTF8Encoding(false));

                var store = new QuestRequirementStore(files);
                store.SetCatalogue(BuildTestCatalogue(), QuestShipClassData.Instance);
                store.Poll();
                Assert(store.DatabaseAvailable, "The main requirement database did not load.");

                IList<QuestRequirementEntry> entries;
                Assert(store.TryGetMainEntries(501, out entries), "Main entry 501 was not found.");
                Assert(!store.HasSupplementEntry(504), "The supplement should not contain 504 yet.");

                var missing = new List<QuestMissingQuest>
                {
                    new QuestMissingQuest { ID = 501, Title = "Already in main" },
                    new QuestMissingQuest { ID = 504, Title = "新任务" },
                };

                int written;
                store.EnsureMissingPlaceholders(missing, out written);
                Assert(written == 1, "Only the truly missing quest should be written.");
                Assert(store.HasSupplementEntry(504), "The supplement index did not include the new placeholder.");

                var supplement = JArray.Parse(File.ReadAllText(files.MissingPath, Encoding.UTF8));
                Assert(supplement.Count == 1, "The supplement file should contain one placeholder.");
                var item = (JObject)supplement[0];
                Assert((int)item["ID"] == 504 &&
                       (string)item["任务名"] == "新任务" &&
                       item["要求"].Type == JTokenType.Null,
                    "The generated missing entry should contain ID, title, and a null requirement.");

                store.EnsureMissingPlaceholders(missing, out written);
                Assert(written == 0, "A second pass must not duplicate the placeholder.");

                var filledJson = @"[
                  { ""ID"": 504, ""任务名"": ""新任务"", ""要求"": [
                    { ""舰"": [""DD""], ""大于等于"": 1 }
                  ] }
                ]";
                File.WriteAllText(files.MissingPath, filledJson, new UTF8Encoding(false));
                store.Poll();

                Assert(store.TryGetSupplementEntries(504, out entries),
                    "Filling the requirement should make the supplement usable.");
                Assert(entries[0].Groups[0].ShipTypes.Contains(2),
                    "The filled supplement requirement was not parsed.");
            }
            finally
            {
                DeleteTestDataDirectory(directory);
            }
        }

        static void NormalizesNewSortieCategoriesForIng()
        {
            var raw = new RawQuestList
            {
                QuestsJson = new JArray
                {
                    new JObject { { "api_no", 1 }, { "api_category", 2 } },
                    new JObject { { "api_no", 2 }, { "api_category", 3 } },
                    new JObject { { "api_no", 3 }, { "api_category", 4 } },
                    new JObject { { "api_no", 4 }, { "api_category", 7 } },
                    new JObject { { "api_no", 5 }, { "api_category", 8 } },
                    new JObject { { "api_no", 6 }, { "api_category", 9 } },
                    new JObject { { "api_no", 7 }, { "api_category", 10 } },
                    new JObject { { "api_no", 8 }, { "api_category", 11 } },
                },
            };

            var mapped = QuestListCategoryNormalizer.NormalizeForIng(raw);
            Assert(mapped == 4, "Expected categories 8, 9, 10, and 11 to be normalized.");
            var quests = (JArray)raw.QuestsJson;
            Assert((int)quests[0]["api_category"] == 2 &&
                   (int)quests[1]["api_category"] == 3 &&
                   (int)quests[2]["api_category"] == 4 &&
                   (int)quests[3]["api_category"] == 7,
                "Known non-sortie/legacy categories must not be changed.");
            Assert((int)quests[4]["api_category"] == 2 &&
                   (int)quests[5]["api_category"] == 2 &&
                   (int)quests[6]["api_category"] == 2 &&
                   (int)quests[7]["api_category"] == 2,
                "Sortie2/Sortie3 and newer sortie variants must become Sortie before ING parses them.");
        }

        static void ReplacesGamePageDescriptionsOnly()
        {
            var replacer = QuestTextReplacer.LoadText(ReadEmbeddedResource("QuestEnhance.BasicString.json"));
            var root = new JObject
            {
                { "api_result", 1 },
                {
                    "api_data",
                    new JObject
                    {
                        {
                            "api_list",
                            new JArray
                            {
                                new JObject
                                {
                                    { "api_no", 201 },
                                    { "api_category", 2 },
                                    { "api_title", "南西諸島沖に出撃せよ！" },
                                    { "api_detail", "鎮守府正面海域の対潜哨戒を強化し、敵潜水艦を制圧せよ！" },
                                },
                                new JObject
                                {
                                    { "api_no", 202 },
                                    { "api_category", 4 },
                                    { "api_title", "練習航海" },
                                    { "api_detail", "練習航海" },
                                },
                                new JObject
                                {
                                    { "api_no", 203 },
                                    { "api_category", 3 },
                                    { "api_title", "南西諸島沖に出撃せよ！" },
                                    { "api_detail", "南西諸島沖に出撃せよ！" },
                                },
                                new JObject
                                {
                                    { "api_no", 204 },
                                    { "api_category", 8 },
                                    { "api_title", "南西諸島沖に出撃せよ！" },
                                    { "api_detail", "鎮守府近海航路の安全確保を強化せよ！" },
                                },
                                new JObject
                                {
                                    { "api_no", 205 },
                                    { "api_category", 10 },
                                    { "api_title", "南西諸島沖に出撃せよ！" },
                                    { "api_detail", "鎮守府正面海域の対潜哨戒を強化し" },
                                },
                            }
                        },
                        {
                            "api_c_list",
                            new JArray
                            {
                                new JObject
                                {
                                    { "api_no", 206 },
                                    { "api_category", 2 },
                                    { "api_title", "練習航海" },
                                    { "api_detail", "鎮守府近海航路の安全確保を強化せよ！" },
                                },
                            }
                        },
                    }
                },
            };

            var session = MakeQuestListSession("svdata=" + root.ToString(Formatting.None));
            int removedList;
            int removedCList;
            int replacedDescriptions;
            var changed = QuestBlockProxyFilter.TryProcessResponse(
                session,
                null,
                replacer,
                out removedList,
                out removedCList,
                out replacedDescriptions);

            Assert(changed, "Game-page quest descriptions were not replaced.");
            Assert(removedList == 0 && removedCList == 0, "No blocking IDs were supplied.");
            Assert(replacedDescriptions == 5, "Only description fields should count as replacements.");

            var parsed = JObject.Parse(session.GetResponseBodyAsString().Substring("svdata=".Length));
            var apiList = (JArray)parsed["api_data"]["api_list"];
            var apiCList = (JArray)parsed["api_data"]["api_c_list"];

            Assert((string)apiList[0]["api_title"] == "南西諸島沖に出撃せよ！",
                "The game-page sortie title must not be changed.");
            Assert((string)apiList[0]["api_detail"] == "「1-5」の対潜哨戒を強化し、敵潜水艦を制圧せよ！",
                "The game-page sortie description was not replaced.");
            Assert((string)apiList[1]["api_detail"] == "远征1",
                "The game-page expedition description was not replaced.");
            Assert((string)apiList[2]["api_detail"] == "南西諸島沖に出撃せよ！",
                "A practice quest description must not be replaced.");
            Assert((string)apiList[3]["api_detail"] == "「1-6」の安全確保を強化せよ！",
                "Category 8 should be handled as a sortie for description replacement.");
            Assert((string)apiList[4]["api_detail"] == "「1-5」の対潜哨戒を強化し",
                "Category 10 should be handled as a sortie for description replacement.");
            Assert((string)apiCList[0]["api_detail"] == "「1-6」の安全確保を強化せよ！",
                "api_c_list descriptions should also be replaced.");

            var noChangeRoot = new JObject
            {
                { "api_result", 1 },
                {
                    "api_data",
                    new JObject
                    {
                        {
                            "api_list",
                            new JArray
                            {
                                new JObject
                                {
                                    { "api_no", 301 },
                                    { "api_category", 2 },
                                    { "api_title", "南西諸島沖に出撃せよ！" },
                                    { "api_detail", "説明文" },
                                },
                            }
                        },
                    }
                },
            };
            var noChangeBody = "svdata=" + noChangeRoot.ToString(Formatting.None);
            var noChangeSession = MakeQuestListSession(noChangeBody);
            Assert(!QuestBlockProxyFilter.TryProcessResponse(
                       noChangeSession,
                       null,
                       replacer,
                       out removedList,
                       out removedCList,
                       out replacedDescriptions),
                "A response with no matching keywords should not be rewritten.");
            Assert(noChangeSession.GetResponseBodyAsString() == noChangeBody,
                "A no-op description replacement changed the response body.");
        }

        static void AppliesQuestTextOverlay()
        {
            var original = StringResources.Instance.Extra;
            try
            {
                var overlay = new QuestExtraStringOverlay();
                const int id = 999001;
                var baseTitle = overlay.GetBaseTitle(id, "テスト");
                Assert(baseTitle == "テスト", "The raw title should be used when no translation exists.");

                Assert(overlay.SetTitle(id, QuestDisplayService.PassPrefix + "テスト"),
                    "Setting the first overlay title should report a change.");
                Assert(overlay.SetDescription(id, "説明"), "Setting the overlay description should report a change.");
                overlay.NotifyIfChanged(true);

                var extra = StringResources.Instance.Extra;
                Assert(extra != null, "The overlay should create/publish extra text resources.");
                Assert(extra.Quests != null &&
                       extra.Quests[id] == QuestDisplayService.PassPrefix + "テスト",
                    "The transformed title was not written to Extra.Quests.");
                Assert(extra.QuestDescriptions != null && extra.QuestDescriptions[id] == "説明",
                    "The transformed description was not written to Extra.QuestDescriptions.");
            }
            finally
            {
                if (original == null)
                {
                    try
                    {
                        QuestResetService.SetNonPublicProperty(StringResources.Instance, "Extra", null);
                    }
                    catch
                    {
                    }
                }
            }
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
