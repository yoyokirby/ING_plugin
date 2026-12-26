using Sakuno.KanColle.Amatsukaze.Extensibility;
using Sakuno.KanColle.Amatsukaze.Game.Models;
using Sakuno.KanColle.Amatsukaze.Plugin.SlotItemCheck;
using System;
using System.Collections.Generic;
using System.ComponentModel.Composition;
using System.ComponentModel.Composition.Hosting;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace SlotItemCheckTests
{
    internal static class Program
    {
        [STAThread]
        static int Main()
        {
            try
            {
                Run();
                Console.WriteLine("SlotItemCheck tests passed.");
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
            TestParsing();
            TestRequirementEvaluation();
            TestChecklistState();
            TestPresentation();
            TestDataRoundTrip();
            TestMefAndPage();
        }

        static SlotItemInventory BuildInventory()
        {
            var inventory = new SlotItemInventory();
            // 7: 8 unlocked (4 unequipped / 4 on ships), 2 locked unequipped.
            for (var i = 0; i < 4; i++) inventory.Add(7, false, false);
            for (var i = 0; i < 4; i++) inventory.Add(7, false, true);
            for (var i = 0; i < 2; i++) inventory.Add(7, true, false);

            // 25: 2 unlocked on ships, 10 locked.
            for (var i = 0; i < 2; i++) inventory.Add(25, false, true);
            for (var i = 0; i < 10; i++) inventory.Add(25, true, false);

            // 13 + 14: 2 + 4 unequipped, 1 on a ship.
            for (var i = 0; i < 2; i++) inventory.Add(13, false, false);
            for (var i = 0; i < 4; i++) inventory.Add(14, false, false);
            inventory.Add(14, false, true);
            return inventory;
        }

        static SlotItemCheckRequirement Req(string ids, string target)
        {
            return new SlotItemCheckRequirement { EquipmentIDsText = ids, TargetText = target };
        }

        static void TestParsing()
        {
            List<int> ids;
            string error;
            True(SlotItemCheckParser.TryParseEquipmentIDs("7", out ids, out error) &&
                 ids.SequenceEqual(new[] { 7 }), "parse single ID");
            True(SlotItemCheckParser.TryParseEquipmentIDs("13+14", out ids, out error) &&
                 ids.SequenceEqual(new[] { 13, 14 }), "parse plus IDs");
            True(SlotItemCheckParser.TryParseEquipmentIDs("13 + 14, 7  7、25", out ids, out error) &&
                 ids.SequenceEqual(new[] { 13, 14, 7, 25 }), "parse mixed separators and dedupe");
            True(!SlotItemCheckParser.TryParseEquipmentIDs("7+x", out ids, out error), "invalid ID token");
            True(!SlotItemCheckParser.TryParseEquipmentIDs(" ", out ids, out error), "empty ID text");

            int target;
            True(SlotItemCheckParser.TryParseTarget("8", out target, out error) && target == 8, "parse target");
            True(!SlotItemCheckParser.TryParseTarget("0", out target, out error), "zero target invalid");
            True(!SlotItemCheckParser.TryParseTarget("abc", out target, out error), "text target invalid");
        }

        static void TestRequirementEvaluation()
        {
            var inventory = BuildInventory();
            var strip = SlotItemCheckEvaluator.EvaluateRequirement(Req("7", "8"), inventory);
            True(strip.Valid, "requirement 7 valid");
            Equal(8, strip.UnlockedTotal, "7 unlocked total");
            Equal(4, strip.UnlockedUnequipped, "7 unlocked unequipped");
            Equal(4, strip.UnlockedEquipped, "7 unlocked equipped");
            Equal(2, strip.LockedTotal, "7 locked total");
            True(strip.UnlockedTotalOK, "7 unlocked total check");
            True(!strip.UnlockedUnequippedOK, "7 unlocked unequipped check");
            True(strip.State == SlotItemCheckRequirementState.Strip, "7 strip state");
            Equal(4, strip.MissingUnequipped, "7 missing unequipped");
            Equal(6, strip.UnlockedUnequippedPlusLockedUnequipped, "7 total unequipped");

            var ready = SlotItemCheckEvaluator.EvaluateRequirement(Req("7", "4"), inventory);
            True(ready.State == SlotItemCheckRequirementState.Ready, "7 ready state");
            Equal(0, ready.MissingUnequipped, "7 no missing");

            var shortage = SlotItemCheckEvaluator.EvaluateRequirement(Req("7", "9"), inventory);
            True(shortage.State == SlotItemCheckRequirementState.Shortage, "7 shortage state");
            True(!shortage.UnlockedTotalOK, "7 shortage total check");
            Equal(1, shortage.MissingUnlocked, "7 missing total");

            var aggregate = SlotItemCheckEvaluator.EvaluateRequirement(Req("13+14", "6"), inventory);
            Equal(6, aggregate.UnlockedUnequipped, "13+14 aggregate unequipped");
            Equal(1, aggregate.UnlockedEquipped, "13+14 aggregate equipped");
            True(aggregate.State == SlotItemCheckRequirementState.Ready, "13+14 ready");

            var lockedIgnored = SlotItemCheckEvaluator.EvaluateRequirement(Req("25", "4"), inventory);
            True(lockedIgnored.State == SlotItemCheckRequirementState.Shortage, "locked not counted");
            Equal(2, lockedIgnored.UnlockedTotal, "25 unlocked total");

            var invalid = SlotItemCheckEvaluator.EvaluateRequirement(Req("7+x", "8"), inventory);
            True(!invalid.Valid && invalid.State == SlotItemCheckRequirementState.Invalid, "invalid IDs");
            True(invalid.Error.IndexOf("装备 ID", StringComparison.Ordinal) >= 0, "invalid IDs error");
            var invalidTarget = SlotItemCheckEvaluator.EvaluateRequirement(Req("7", "0"), inventory);
            True(!invalidTarget.Valid, "invalid target");
        }

        static void TestChecklistState()
        {
            var inventory = BuildInventory();
            var empty = new SlotItemChecklist { Title = "empty" };
            True(SlotItemCheckEvaluator.EvaluateChecklist(empty, inventory).State ==
                 SlotItemChecklistState.Empty, "empty checklist");

            var checklist = new SlotItemChecklist
            {
                Title = "test",
                Requirements = new List<SlotItemCheckRequirement>
                {
                    Req("7", "4"), Req("25", "2"),
                },
            };
            True(SlotItemCheckEvaluator.EvaluateChecklist(checklist, inventory).State ==
                 SlotItemChecklistState.Strip, "checklist strip aggregate");
            checklist.Requirements.Add(Req("7", "9"));
            True(SlotItemCheckEvaluator.EvaluateChecklist(checklist, inventory).State ==
                 SlotItemChecklistState.Shortage, "checklist shortage priority");
            checklist.Requirements.Add(Req("x", "1"));
            True(SlotItemCheckEvaluator.EvaluateChecklist(checklist, inventory).State ==
                 SlotItemChecklistState.Invalid, "checklist invalid priority");
        }

        static void TestPresentation()
        {
            var inventory = BuildInventory();
            var strip = SlotItemCheckEvaluator.EvaluateRequirement(Req("7", "8"), inventory);
            var stripText = SlotItemCheckPresentation.RequirementStatus(strip);
            Equal("未上锁8(未装备4/已装备4) 需要解除装备", stripText, "compact strip line");

            var ready = SlotItemCheckEvaluator.EvaluateRequirement(Req("7", "4"), inventory);
            Equal("未上锁8(未装备4/已装备4) 达标",
                SlotItemCheckPresentation.RequirementStatus(ready), "compact ready line");

            var shortage = SlotItemCheckEvaluator.EvaluateRequirement(Req("7", "9"), inventory);
            Equal("未上锁8(未装备4/已装备4) 装备不足",
                SlotItemCheckPresentation.RequirementStatus(shortage), "compact shortage line");

            Equal("需要解除装备", SlotItemCheckPresentation.ChecklistStatus(SlotItemChecklistState.Strip),
                "checklist strip wording");
            True(SlotItemCheckPresentation.RequirementToolTip(strip).IndexOf("已上锁 2", StringComparison.Ordinal) >= 0,
                "locked count kept in tooltip");
            True(SlotItemCheckPresentation.RequirementToolTip(strip).IndexOf("需要扒船", StringComparison.Ordinal) < 0,
                "old wording removed");
        }

        static void TestDataRoundTrip()
        {
            var source = new List<SlotItemChecklist>
            {
                new SlotItemChecklist
                {
                    Title = "継戦支援能力の整備",
                    Requirements = new List<SlotItemCheckRequirement>
                    {
                        Req("7", "8"), Req("25", "4"), Req("13+14", "6"),
                    },
                },
                new SlotItemChecklist
                {
                    Title = "input state",
                    Requirements = new List<SlotItemCheckRequirement> { Req("bad+x", "") },
                },
            };

            var json = SlotItemCheckData.Serialize(source);
            var parsed = SlotItemCheckData.Parse(json);
            Equal(2, parsed.Count, "round-trip count");
            Equal("継戦支援能力の整備", parsed[0].Title, "round-trip title");
            Equal(3, parsed[0].Requirements.Count, "round-trip requirement count");
            Equal("13+14", parsed[0].Requirements[2].EquipmentIDsText, "round-trip IDs");
            Equal("6", parsed[0].Requirements[2].TargetText, "round-trip target");
            Equal("bad+x", parsed[1].Requirements[0].EquipmentIDsText, "raw invalid text kept");
            Equal(string.Empty, parsed[1].Requirements[0].TargetText, "empty target kept");

            var empty = SlotItemCheckData.Parse("[]");
            Equal(0, empty.Count, "empty array");
            var nulls = SlotItemCheckData.Parse("[null, {\"Title\": null, \"Requirements\": null}]");
            True(nulls.Count == 2 && nulls[0] != null && nulls[0].Requirements != null, "normalized nulls");
        }

        static void TestMefAndPage()
        {
            var catalog = new AssemblyCatalog(typeof(SlotItemCheckPlugin).Assembly);
            using (var container = new CompositionContainer(catalog))
            {
                var plugin = container.GetExports<IPlugin, IPluginMetadata>().Single();
                True(plugin.Metadata.Name == "SlotItemCheck", "MEF plugin name");
                True(plugin.Metadata.Version == "1.0.3", "MEF plugin version");
                True(plugin.Metadata.Guid == "875DDF35-3600-411E-8C42-C2130D58CF4D", "MEF plugin guid");

                var toolPane = container.GetExports<IToolPane, IPluginMetadata>().Single();
                True(toolPane.Metadata.Name == "SlotItemCheck", "MEF tool name");
                Equal("装备数量检查", toolPane.Value.Name, "tool pane name");
                True(toolPane.Value.View != null, "tool view");
            }

            SlotItemCheckIconFactory.Factory = delegate(EquipmentIconType type)
            {
                return new TextBlock { Text = type.ToString() };
            };

            var page = new SlotItemCheckToolPane();
            True(ContainsText(page, "装备数量检查"), "page title");
            True(ContainsButton(page, "新建清单"), "new checklist button");
            page.Measure(new Size(1000, 720));
            page.Arrange(new Rect(0, 0, 1000, 720));
            page.UpdateLayout();

            var settings = new SlotItemCheckSettings(new[]
            {
                new SlotItemChecklist
                {
                    Title = "継戦支援能力の整備",
                    Requirements = new List<SlotItemCheckRequirement>
                    {
                        Req("7", "8"), Req("25", "4"), Req("13+14", "6"),
                    },
                },
            });
            var populated = new SlotItemCheckToolPane(settings);
            True(ContainsText(populated, "継戦支援能力の整備"), "confirmed title is text");
            True(!ContainsTextBox(populated, "継戦支援能力の整備"), "confirmed title has no input box");
            True(ContainsButton(populated, "编辑"), "edit button in view mode");
            True(!ContainsButton(populated, "添加装备要求"), "add requirement hidden in view mode");
            True(ContainsTextContaining(populated, "未上锁"), "compact requirement result");
            True(ContainsTextContaining(populated, "装备不足"), "shortage status in view mode");
            populated.Measure(new Size(1000, 720));
            populated.Arrange(new Rect(0, 0, 1000, 720));
            populated.UpdateLayout();

            var invalidSettings = new SlotItemCheckSettings(new[]
            {
                new SlotItemChecklist
                {
                    Title = "待编辑",
                    Requirements = new List<SlotItemCheckRequirement> { Req("bad+x", string.Empty) },
                },
            });
            var invalid = new SlotItemCheckToolPane(invalidSettings);
            True(ContainsButton(invalid, "完成"), "invalid checklist opens in edit mode");
            True(ContainsButton(invalid, "添加装备要求"), "add requirement shown in edit mode");
            True(ContainsTextBox(invalid, "bad+x"), "invalid raw input kept for editing");
            invalid.Measure(new Size(1000, 720));
            invalid.Arrange(new Rect(0, 0, 1000, 720));
            invalid.UpdateLayout();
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

        static bool ContainsTextContaining(DependencyObject root, string part)
        {
            if (root == null)
                return false;
            var block = root as TextBlock;
            if (block != null && block.Text != null &&
                block.Text.IndexOf(part, StringComparison.Ordinal) >= 0)
            {
                return true;
            }
            foreach (var child in LogicalTreeHelper.GetChildren(root))
            {
                var dependencyObject = child as DependencyObject;
                if (dependencyObject != null && ContainsTextContaining(dependencyObject, part))
                    return true;
            }
            return false;
        }

        static bool ContainsTextBox(DependencyObject root, string text)
        {
            if (root == null)
                return false;
            var box = root as TextBox;
            if (box != null && box.Text == text)
                return true;
            foreach (var child in LogicalTreeHelper.GetChildren(root))
            {
                var dependencyObject = child as DependencyObject;
                if (dependencyObject != null && ContainsTextBox(dependencyObject, text))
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
