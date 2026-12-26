using Sakuno.KanColle.Amatsukaze.Extensibility;
using Sakuno.KanColle.Amatsukaze.Game;
using Sakuno.KanColle.Amatsukaze.Game.Models;
using Sakuno.KanColle.Amatsukaze.Game.Models.Raw;
using Sakuno.KanColle.Amatsukaze.Plugin.UseItemCheck;
using System;
using System.Collections.Generic;
using System.ComponentModel.Composition;
using System.ComponentModel.Composition.Hosting;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;

namespace UseItemCheckTests
{
    internal static class Program
    {
        [STAThread]
        static int Main()
        {
            try
            {
                Run();
                Console.WriteLine("UseItemCheck tests passed.");
                return 0;
            }
            catch (Exception exception)
            {
                Console.Error.WriteLine(exception.ToString());
                return 1;
            }
        }

        static void Run()
        {
            TestCatalog();
            TestMaterialAndMedalSources();
            TestEquipmentConsumableCounts();
            TestGameCountSource();
            TestMasterItemSource();
            TestLayout();
            TestPickupParsing();
            TestPage();
            TestMef();
        }

        static void TestCatalog()
        {
            var names = new Dictionary<int, string>
            {
                { 1, "高速修復材" },
                { 4, "改修資材" },
                { 10, "高速修復材" },
                { 11, "高速建造材" },
                { 12, "開発資材" },
                { 31, "燃料" },
                { 32, "弾薬" },
                { 33, "鋼材" },
                { 34, "ボーキサイト" },
                { 50, "応急修理要員" },
                { 66, "戦闘糧食" },
                { 76, "戦闘糧食(特別なおにぎり)" },
                { 80, "Xmas Select Gift Box" },
                { 93, "鰯" },
                { 105, "格納庫増設" },
            };
            var counts = new Dictionary<int, int>
            {
                { 1, 5 },
                { 10, 5 },
                { 11, 0 },
                { 49, 7 },
                { 80, 2 },
            };

            var entries = UseItemCatalog.Build(names, counts);
            Equal(5, Find(entries, 1).Count, "first item count");
            Equal("高速修復材", Find(entries, 1).Name, "first item name");
            Equal(0, Find(entries, 11).Count, "missing count defaults to zero");
            Equal("ID 49", Find(entries, 49).Name, "unknown name fallback");
            Equal(7, Find(entries, 49).Count, "count-only item count");
            True(Find(entries, 50) != null, "old hidden repair team is visible again");
            True(Find(entries, 66) != null, "old hidden combat ration is visible again");
            True(Find(entries, 76) != null, "old hidden onigiri is visible again");
            True(Find(entries, 80) != null, "old hidden Xmas box is visible again");
            True(Find(entries, 93) != null, "old hidden sardine is visible again");
            True(Find(entries, 105) != null, "new Hangar Expansion is visible");
            True(Find(entries, 31) == null && Find(entries, 32) == null &&
                 Find(entries, 33) == null && Find(entries, 34) == null,
                "the four resource counters are excluded from the displayed useitem catalog");
            True(UseItemCatalog.IsDisplayedID(50) && UseItemCatalog.IsDisplayedID(93),
                "old visibility filter no longer hides inventory items");
            True(!UseItemCatalog.IsDisplayedID(31) && !UseItemCatalog.IsDisplayedID(34),
                "resource IDs remain excluded");

            var noNames = UseItemCatalog.Build(
                new Dictionary<int, string> { { 10, string.Empty } },
                new Dictionary<int, int> { { 10, 2 } });
            True(noNames.Count == 1 && noNames[0].Name == "ID 10", "empty name fallback");

            var signatureA = UseItemCatalog.Signature(entries);
            counts[10] = 6;
            var changed = UseItemCatalog.Build(names, counts);
            True(signatureA != UseItemCatalog.Signature(changed), "signature changes with count");
            Equal(6, Find(changed, 10).Count, "changed count applied");
        }

        static void TestMaterialAndMedalSources()
        {
            var game = KanColleGame.Current;
            var port = game.Port;
            var materials = port.Materials;

            game.MasterInfo.Update(new RawMasterInfo
            {
                Items = new[]
                {
                    new RawItemInfo { ID = 1, Name = "高速修復材" },
                    new RawItemInfo { ID = 2, Name = "高速建造材" },
                    new RawItemInfo { ID = 3, Name = "開発資材" },
                    new RawItemInfo { ID = 4, Name = "改修資材" },
                    new RawItemInfo { ID = 61, Name = "甲種勲章" },
                },
            });

            var oldAdmiral = port.Admiral;
            var ids = new[] { 1, 2, 3, 4, 61 };
            var oldItems = new Dictionary<int, int>();
            var missingItems = new List<int>();
            foreach (var id in ids)
            {
                int count;
                if (port.Items.TryGetValue(id, out count))
                    oldItems[id] = count;
                else
                    missingItems.Add(id);
                port.Items[id] = 999;
            }

            var oldMaterials = new[]
            {
                materials.Fuel, materials.Bullet, materials.Steel, materials.Bauxite,
                materials.InstantConstruction, materials.Bucket,
                materials.DevelopmentMaterial, materials.ImprovementMaterial,
            };

            try
            {
                SetMaterials(materials, 111, 222, 333, 444, 15, 16, 17, 18);
                SetAdmiral(port, new RawBasic { Medals = 42 });

                var entries = UseItemCatalog.BuildForGame();
                Equal(16, Find(entries, 1).Count, "bucket count comes from api_material");
                Equal(15, Find(entries, 2).Count, "instant construction count comes from api_material");
                Equal(17, Find(entries, 3).Count, "development material count comes from api_material");
                Equal(18, Find(entries, 4).Count, "improvement material count comes from api_material");
                Equal(42, Find(entries, 61).Count, "first class medals count comes from api_basic.api_medals");
                Equal("高速修復材", Find(entries, 1).Name, "master name still read normally");
            }
            finally
            {
                SetMaterials(materials, oldMaterials[0], oldMaterials[1], oldMaterials[2], oldMaterials[3],
                    oldMaterials[4], oldMaterials[5], oldMaterials[6], oldMaterials[7]);
                foreach (var id in ids)
                {
                    if (oldItems.ContainsKey(id))
                        port.Items[id] = oldItems[id];
                    else if (missingItems.Contains(id))
                        port.Items.Remove(id);
                }

                var admiralProperty = typeof(Port).GetProperty("Admiral");
                if (admiralProperty != null)
                    admiralProperty.SetValue(port, oldAdmiral, null);
            }
        }

        static void TestEquipmentConsumableCounts()
        {
            var game = KanColleGame.Current;
            var port = game.Port;
            game.MasterInfo.Update(new RawMasterInfo
            {
                Items = new[]
                {
                    new RawItemInfo { ID = 50, Name = "応急修理要員" },
                    new RawItemInfo { ID = 51, Name = "応急修理女神" },
                    new RawItemInfo { ID = 66, Name = "戦闘糧食" },
                    new RawItemInfo { ID = 67, Name = "洋上補給" },
                    new RawItemInfo { ID = 69, Name = "秋刀魚の缶詰" },
                    new RawItemInfo { ID = 76, Name = "戦闘糧食(特別なおにぎり)" },
                },
                Equipment = new[]
                {
                    new RawEquipmentInfo { ID = 42, Name = "応急修理要員", Type = new[] { 0, 0, 23, 14, 0 } },
                    new RawEquipmentInfo { ID = 43, Name = "応急修理女神", Type = new[] { 0, 0, 23, 14, 0 } },
                    new RawEquipmentInfo { ID = 145, Name = "戦闘糧食", Type = new[] { 0, 0, 43, 34, 0 } },
                    new RawEquipmentInfo { ID = 146, Name = "洋上補給", Type = new[] { 0, 0, 44, 35, 0 } },
                    new RawEquipmentInfo { ID = 150, Name = "秋刀魚の缶詰", Type = new[] { 0, 0, 43, 34, 0 } },
                    new RawEquipmentInfo { ID = 241, Name = "戦闘糧食(特別なおにぎり)", Type = new[] { 0, 0, 43, 34, 0 } },
                },
            });

            var useItemIDs = new[] { 50, 51, 66, 67, 69, 76 };
            var oldCounts = new Dictionary<int, int>();
            var missingItems = new List<int>();
            foreach (var id in useItemIDs)
            {
                int count;
                if (port.Items.TryGetValue(id, out count))
                    oldCounts[id] = count;
                else
                    missingItems.Add(id);
                port.Items[id] = 999;
            }

            var raws = new List<RawEquipment>();
            AddEquipment(raws, 42, 2);
            AddEquipment(raws, 43, 1);
            AddEquipment(raws, 145, 2);
            AddEquipment(raws, 146, 3);
            AddEquipment(raws, 150, 4);
            AddEquipment(raws, 241, 5);
            AddEquipment(raws, 1, 1);

            try
            {
                SetEquipment(port, raws.ToArray());
                var entries = UseItemCatalog.BuildForGame();
                Equal(2, Find(entries, 50).Count, "emergency repair personnel count comes from Port.Equipment");
                Equal(1, Find(entries, 51).Count, "emergency repair goddess count comes from Port.Equipment");
                Equal(2, Find(entries, 66).Count, "combat ration count comes from Port.Equipment");
                Equal(3, Find(entries, 67).Count, "underway replenishment count comes from Port.Equipment");
                Equal(4, Find(entries, 69).Count, "canned saury count comes from Port.Equipment");
                Equal(5, Find(entries, 76).Count, "special onigiri count comes from Port.Equipment");
                Equal("応急修理要員", Find(entries, 50).Name, "equipment-backed useitem name still read normally");
            }
            finally
            {
                SetEquipment(port, new RawEquipment[0]);
                foreach (var id in useItemIDs)
                {
                    if (oldCounts.ContainsKey(id))
                        port.Items[id] = oldCounts[id];
                    else if (missingItems.Contains(id))
                        port.Items.Remove(id);
                }
            }
        }

        static void AddEquipment(IList<RawEquipment> raws, int equipmentID, int count)
        {
            for (var i = 0; i < count; i++)
            {
                raws.Add(new RawEquipment
                {
                    ID = raws.Count + 1,
                    EquipmentID = equipmentID,
                });
            }
        }

        static void SetEquipment(Port port, RawEquipment[] data)
        {
            var method = typeof(Port).GetMethod("UpdateEquipment", BindingFlags.Instance | BindingFlags.NonPublic);
            True(method != null, "ING Port.UpdateEquipment exists");
            method.Invoke(port, new object[] { data });
        }

        static void TestGameCountSource()
        {
            const int itemID = 987654;
            var items = KanColleGame.Current.Port.Items;
            items[itemID] = 7;
            try
            {
                var entries = UseItemCatalog.BuildForGame();
                var found = entries.FirstOrDefault(entry => entry.ID == itemID);
                True(found != null, "game count item present");
                True(found.Count == 7, "game count read from require_info-backed Port.Items");
                True(found.Name == "ID 987654", "unknown master name fallback");
            }
            finally
            {
                items.Remove(itemID);
            }
        }

        static void TestMasterItemSource()
        {
            KanColleGame.Current.MasterInfo.Update(new RawMasterInfo
            {
                Items = new[]
                {
                    new RawItemInfo { ID = 123456, Name = "测试道具" },
                },
            });

            var entries = UseItemCatalog.BuildForGame();
            var found = entries.FirstOrDefault(entry => entry.ID == 123456);
            True(found != null, "master item present");
            True(found.Name == "测试道具", "master item name read by enumeration");
            True(found.Count == 0, "master item without player count");
        }

        static void TestLayout()
        {
            var layout = UseItemLayout.Load();
            True(layout.Warning == null, "item_positions.json loaded without a warning: " + layout.Warning);
            True(layout.StandardRows.Length == 4 && layout.StandardRows[0].Length == 8,
                "standard cabinet is 4 rows x 8 columns");
            True(layout.ExpandedRows.Length == 4 && layout.ExpandedRows[0].Length == 5,
                "expanded cabinet is 4 rows x 5 columns");
            True(layout.LimitedIDs.Length == 13, "all 13 seasonal items are listed");
            True(layout.LimitedColumns == 5, "seasonal columns setting");

            Equal(55, layout.StandardRows[0][0], "standard 1-1 is marriage documents");
            Equal(1, layout.StandardRows[2][0], "standard 3-1 is instant repair");
            Equal(0, layout.StandardRows[2][6], "standard 3-7 seasonal slot is left empty");
            Equal(0, layout.StandardRows[2][7], "standard 3-8 seasonal slot is left empty");
            Equal(66, layout.StandardRows[3][4], "standard 4-5 is combat ration");
            Equal(78, layout.ExpandedRows[0][2], "expanded 1-3 is action report");
            Equal(103, layout.ExpandedRows[0][4], "expanded 1-5 is arsenal expansion key");
            Equal(0, layout.ExpandedRows[0][0], "expanded 1-1 seasonal slot is left empty");
            Equal(0, layout.ExpandedRows[3][2], "expanded 4-3 seasonal slot is left empty");
            Equal(102, layout.ExpandedRows[3][3], "expanded 4-4 is special aviation ration");

            var seasonal = new HashSet<int>(layout.LimitedIDs);
            var all = new HashSet<int>();
            var groups = new[] { layout.StandardRows, layout.ExpandedRows };
            foreach (var rows in groups)
            {
                foreach (var row in rows)
                {
                    foreach (var id in row)
                    {
                        if (id <= 0)
                            continue;
                        True(seasonal.Add(id), "seasonal item " + id + " must not also be placed in a cabinet");
                        True(all.Add(id), "item ID " + id + " must appear only once in the layout");
                    }
                }
            }
            True(all.Count == 45, "45 permanent items are placed in the two cabinets");
            True(layout.LimitedIDs.Contains(62) && layout.LimitedIDs.Contains(80) &&
                 layout.LimitedIDs.Contains(96) && layout.LimitedIDs.Contains(97),
                "period-limited IDs include old and current seasonal items");
            True(!layout.LimitedIDs.Contains(98) && !layout.LimitedIDs.Contains(102),
                "permanent expanded items are not classified as seasonal");

            foreach (var id in all)
                True(UseItemIconLibrary.GetIcon(id) != null, "icon exists for mapped item " + id);
            foreach (var id in layout.LimitedIDs)
                True(UseItemIconLibrary.GetIcon(id) != null, "icon exists for seasonal item " + id);

            var rejected = false;
            try
            {
                UseItemLayout.Parse("{\"standard\":[[1,2],[3]],\"expanded\":[[1]],\"limited\":[]}");
            }
            catch (FormatException)
            {
                rejected = true;
            }
            True(rejected, "ragged mapping rows are rejected");

            var embedded = UseItemLayout.LoadEmbedded();
            Equal(13, embedded.LimitedIDs.Length, "embedded fallback mapping exists");
        }

        static void TestPickupParsing()
        {
            var parsed = UseItemPickupList.Parse("10, 1, 4;10,0,-1,bad");
            True(parsed.Count == 3 && parsed[0] == 10 && parsed[1] == 1 && parsed[2] == 4,
                "pickup IDs parse in selection order without duplicates or invalid values");
            Equal("10,1,4", UseItemPickupList.Serialize(parsed), "pickup IDs serialize");

            var memory = new UseItemPickupList(false);
            memory.Toggle(10);
            memory.Toggle(1);
            True(memory.Contains(10) && memory.Contains(1), "pickup toggle adds IDs");
            memory.Toggle(10);
            True(!memory.Contains(10) && memory.Contains(1), "pickup toggle removes IDs");
        }

        static void TestPage()
        {
            var items = new List<UseItemEntry>
            {
                new UseItemEntry { ID = 1, Name = "高速修復材", Count = 7 },
                new UseItemEntry { ID = 50, Name = "応急修理要員", Count = 12 },
                new UseItemEntry { ID = 78, Name = "戦闘詳報", Count = 3 },
                new UseItemEntry { ID = 62, Name = "菱餅", Count = 4 },
                new UseItemEntry { ID = 31, Name = "燃料", Count = 999 },
                new UseItemEntry { ID = 999999, Name = "未分类测试", Count = 2 },
            };

            var page = new UseItemCheckToolPane(items);
            True(ContainsText(page, "道具一览"), "page title");
            True(ContainsText(page, "Pick up"), "pickup section");
            True(ContainsText(page, "通常"), "standard cabinet section");
            True(ContainsText(page, "扩张"), "expanded cabinet section");
            True(ContainsText(page, "期间限定"), "seasonal section");
            True(ContainsText(page, "其他持有"), "unclassified items section");

            var repairTiles = FindEntryTiles(page, 1);
            True(repairTiles.Count == 1, "mapped item appears exactly once before pickup");
            True(ContainsText(repairTiles[0], "7"), "count number is shown on the item tile");
            True(ToString(repairTiles[0].ToolTip).Contains("高速修復材"),
                "item name is available in the tooltip");
            var repairImage = LogicalTreeHelper.GetChildren(repairTiles[0]).OfType<Image>().FirstOrDefault();
            True(repairImage != null && repairImage.Source != null, "item tile shows its sliced icon");

            True(FindEntryTiles(page, 50).Count == 1, "previously hidden repair team is shown again");
            True(FindEntryTiles(page, 78).Count == 1, "expanded item is positioned");
            True(FindEntryTiles(page, 62).Count == 1, "seasonal item is in the limited section");
            True(FindEntryTiles(page, 31).Count == 0, "fuel resource counter is not shown");
            True(FindEntryTiles(page, 999999).Count == 1, "held unclassified item is shown in fallback section");

            True(page.Pickup.IDs.Count == 0, "pickup starts empty in test mode");
            var starButtons = FindButtonsByTag(page, 1);
            True(starButtons.Count == 1, "mapped item has one star button before pickup");
            starButtons[0].RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent, starButtons[0]));
            True(page.Pickup.Contains(1), "clicking the star adds the item to pickup");
            True(FindEntryTiles(page, 1).Count == 2, "picked item is also shown at the top");

            var secondStarButtons = FindButtonsByTag(page, 1);
            True(secondStarButtons.Count == 2, "both the pickup copy and the cabinet copy are interactive");
            secondStarButtons[0].RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent, secondStarButtons[0]));
            True(!page.Pickup.Contains(1), "clicking a star again removes the item from pickup");
            True(FindEntryTiles(page, 1).Count == 1, "pickup removal rebuilds the page");

            page.Measure(new Size(1000, 1800));
            page.Arrange(new Rect(0, 0, 1000, 1800));
            page.UpdateLayout();
        }

        static void TestMef()
        {
            var catalog = new AssemblyCatalog(typeof(UseItemCheckPlugin).Assembly);
            using (var container = new CompositionContainer(catalog))
            {
                var plugin = container.GetExports<IPlugin, IPluginMetadata>().Single();
                True(plugin.Metadata.Name == "UseItemCheck", "MEF plugin name");
                True(plugin.Metadata.Version == "1.1.1", "MEF plugin version");
                True(plugin.Metadata.Guid == "D9B1087C-DD6D-4D40-82B9-30AEBADBC81B", "MEF plugin guid");

                var toolPane = container.GetExports<IToolPane, IPluginMetadata>().Single();
                True(toolPane.Metadata.Name == "UseItemCheck", "MEF tool name");
                Equal("道具一览", toolPane.Value.Name, "tool pane name");
                True(toolPane.Value.View != null, "tool view lazy value");
            }
        }

        static UseItemEntry Find(IList<UseItemEntry> entries, int id)
        {
            return entries.FirstOrDefault(entry => entry.ID == id);
        }

        static void SetMaterials(Materials materials, params int[] values)
        {
            var method = typeof(Materials).GetMethod(
                "Update",
                BindingFlags.Instance | BindingFlags.NonPublic,
                null,
                new[] { typeof(int[]) },
                null);
            True(method != null, "ING Materials.Update(int[]) exists");
            method.Invoke(materials, new object[] { values });
        }

        static void SetAdmiral(Port port, RawBasic basic)
        {
            var method = typeof(Port).GetMethod("UpdateAdmiral", BindingFlags.Instance | BindingFlags.NonPublic);
            True(method != null, "ING Port.UpdateAdmiral exists");
            method.Invoke(port, new object[] { basic });
        }

        static List<FrameworkElement> FindEntryTiles(DependencyObject root, int id)
        {
            var results = new List<FrameworkElement>();
            CollectEntryTiles(root, id, results);
            return results;
        }

        static void CollectEntryTiles(DependencyObject root, int id, IList<FrameworkElement> results)
        {
            if (root == null)
                return;
            var element = root as FrameworkElement;
            if (element != null)
            {
                var entry = element.Tag as UseItemEntry;
                if (entry != null && entry.ID == id)
                    results.Add(element);
            }
            foreach (var child in LogicalTreeHelper.GetChildren(root))
            {
                var dependencyObject = child as DependencyObject;
                if (dependencyObject != null)
                    CollectEntryTiles(dependencyObject, id, results);
            }
        }

        static List<Button> FindButtonsByTag(DependencyObject root, int id)
        {
            var results = new List<Button>();
            CollectButtonsByTag(root, id, results);
            return results;
        }

        static void CollectButtonsByTag(DependencyObject root, int id, IList<Button> results)
        {
            if (root == null)
                return;
            var button = root as Button;
            if (button != null && button.Tag is int && (int)button.Tag == id)
                results.Add(button);
            foreach (var child in LogicalTreeHelper.GetChildren(root))
            {
                var dependencyObject = child as DependencyObject;
                if (dependencyObject != null)
                    CollectButtonsByTag(dependencyObject, id, results);
            }
        }

        static string ToString(object value)
        {
            return value == null ? string.Empty : value.ToString();
        }

        static bool ContainsText(DependencyObject root, string text)
        {
            if (root == null)
                return false;
            var block = root as TextBlock;
            if (block != null && block.Text == text)
                return true;
            foreach (var child in LogicalTreeHelper.GetChildren(root))
            {
                var dependencyObject = child as DependencyObject;
                if (dependencyObject != null && ContainsText(dependencyObject, text))
                    return true;
            }
            return false;
        }

        static void True(bool condition, string message)
        {
            if (!condition)
                throw new Exception("Assertion failed: " + message);
        }

        static void Equal(int expected, int actual, string message)
        {
            if (expected != actual)
                throw new Exception("Assertion failed: " + message + " expected " + expected + " actual " + actual);
        }

        static void Equal(string expected, string actual, string message)
        {
            if (!string.Equals(expected, actual, StringComparison.Ordinal))
                throw new Exception("Assertion failed: " + message + " expected " + expected + " actual " + actual);
        }
    }
}
