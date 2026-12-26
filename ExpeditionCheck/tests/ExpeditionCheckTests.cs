using Sakuno.KanColle.Amatsukaze.Extensibility;
using Sakuno.KanColle.Amatsukaze.Plugin.ExpeditionCheck;
using System;
using System.Collections.Generic;
using System.ComponentModel.Composition;
using System.ComponentModel.Composition.Hosting;
using System.Linq;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;

namespace ExpeditionCheckTests
{
    internal static class Program
    {
        static List<ExpeditionRequirement> _requirements;

        [STAThread]
        static int Main()
        {
            try
            {
                _requirements = ExpeditionRequirementData.Load();
                Run();
                Console.WriteLine("ExpeditionCheck tests passed.");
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
            TestData();
            TestBasicExpedition();
            TestMissingAndSupply();
            TestMoraleAndSparkle();
            TestDrumBigSuccess();
            TestFlagshipBigSuccess();
            TestCompositionAndCve();
            TestAllRequirementsWithoutFleet();
            TestPluginMetadata();
            TestPluginAndPageConstruction();
        }

        static ExpeditionRequirement Req(int id)
        {
            var req = _requirements.FirstOrDefault(x => x.ID == id);
            True(req != null, "requirement " + id);
            return req;
        }

        static ExpeditionState State(params ExpeditionShipState[] ships)
        {
            var state = new ExpeditionState();
            for (var deck = 2; deck <= 4; deck++)
                state.SetFleet(new ExpeditionFleetState { DeckID = deck });
            var fleet = new ExpeditionFleetState { DeckID = 2 };
            if (ships != null)
                fleet.Ships.AddRange(ships);
            state.SetFleet(fleet);
            return state;
        }

        static ExpeditionShipState Ship(int level = 1, int condition = 50, int type = 2,
            string name = null, int firepower = 0, int aa = 0, int asw = 0, int los = 0,
            bool needsResupply = false, int drums = 0)
        {
            return new ExpeditionShipState
            {
                Name = name ?? "舰",
                Type = type,
                Level = level,
                Condition = condition,
                Firepower = firepower,
                AA = aa,
                ASW = asw,
                LoS = los,
                NeedsResupply = needsResupply,
                Drums = drums,
            };
        }

        static void TestData()
        {
            Equal(65, _requirements.Count, "requirement count");
            var first = Req(1);
            Equal("1", first.Code, "expedition 1 code");
            Equal("練習航海", first.DisplayName, "expedition 1 Japanese name");
            True(ExpeditionCheckEvaluator.IsKnownExpeditionArea(7), "known area 7");
            True(!ExpeditionCheckEvaluator.IsKnownExpeditionArea(6), "unknown area 6");
            True(!ExpeditionCheckEvaluator.IsKnownExpeditionArea(99), "other area 99");
            Equal("海防/驱逐2", ExpeditionCheckEvaluator.FormatShiptypeRules(new[]
            {
                new ExpeditionShiptypeRule { Shiptype = new[] { 1, 2 }, Count = 2 },
            }), "shiptype rule format");
            Equal("100%", ExpeditionCheckEvaluator.FormatBigSuccessRate(100), "rate 100");
            Equal("0%", ExpeditionCheckEvaluator.FormatBigSuccessRate(0), "rate 0");
            Equal("80.8%", ExpeditionCheckEvaluator.FormatBigSuccessRate(80.81), "rate 80.81");
            True(_requirements.Any(r => r.ID == 203 && !ExpeditionCheckEvaluator.IsKnownExpeditionArea(r.Area)),
                "other-area expedition present");
        }

        static void TestBasicExpedition()
        {
            var req = Req(1);
            var state = State(Ship(1, 50), Ship(1, 50));
            var result = ExpeditionCheckEvaluator.Evaluate(req, 2, state);
            True(result.OK, "expedition 1 regular check");
            Equal(0, result.Missing.Count, "expedition 1 missing");
            Equal(2, result.Summary.ShipCount, "expedition 1 ship count");
            Equal(1, result.Summary.FlagshipLv, "expedition 1 flagship level");
            Equal(2, result.Summary.SparkledCount, "expedition 1 sparkled");
            True(result.Summary.AllSparkled, "expedition 1 all sparkled");
            True(result.BigSuccess.OK, "expedition 1 big success");
            Equal("normal", result.BigSuccess.Kind, "expedition 1 big success kind");
            Near(100, result.BigSuccess.Rate, "expedition 1 big success rate");
            Equal("全闪", result.BigSuccess.Note, "expedition 1 big success note");

            var missing = ExpeditionCheckEvaluator.Evaluate(req, 2, State(Ship(1, 50)));
            True(!missing.OK, "one-ship expedition fails");
            True(missing.Missing.Any(m => m.StartsWith("舰数")), "one-ship missing count");
        }

        static void TestMissingAndSupply()
        {
            var req = Req(4);
            var passing = State(
                Ship(5, 50, 3, "轻巡"),
                Ship(5, 50, 2, "驱逐"),
                Ship(5, 50, 1, "海防"));
            var result = ExpeditionCheckEvaluator.Evaluate(req, 2, passing);
            True(result.OK, "expedition 4 regular check");
            True(result.BigSuccess.OK, "expedition 4 all sparkled");
            True(result.Items.Any(i => i.Label == "舰队构成" && i.OK), "composition item passed");

            var noFleet = ExpeditionCheckEvaluator.Evaluate(Req(1), 2, new ExpeditionState());
            True(!noFleet.OK, "empty state fails");
            True(noFleet.Missing.Contains("无舰队"), "empty state missing fleet");
            True(!noFleet.Items[0].OK && noFleet.Items[0].Label == "舰队编入舰娘", "empty state first item");

            var supply = State(
                Ship(5, 50, 3, "轻巡"),
                Ship(5, 50, 2, "驱逐"),
                Ship(5, 50, 1, "海防", needsResupply: true));
            var supplyResult = ExpeditionCheckEvaluator.Evaluate(req, 2, supply);
            True(!supplyResult.OK, "resupply failure");
            True(supplyResult.Missing.Contains("补给1"), "resupply missing label");
            True(supplyResult.Items.Any(i => i.Label == "舰队补给（1舰未补给）" && !i.OK),
                "resupply item");
        }

        static void TestMoraleAndSparkle()
        {
            var moraleReq = Req(1);
            var low = ExpeditionCheckEvaluator.Evaluate(moraleReq, 2,
                State(Ship(1, 10), Ship(1, 10)));
            True(!low.OK, "low morale expedition 1 fails");
            True(low.Missing.Contains("士气28+"), "morale missing label");
            True(low.Items.Any(i => i.Label == "全员士气至少为28（2舰不足）" && !i.OK),
                "morale item");
            True(!low.BigSuccess.OK && Math.Abs(low.BigSuccess.Rate) < 1e-9, "low morale big success zero");

            var normalReq = Req(4);
            var normal = ExpeditionCheckEvaluator.Evaluate(normalReq, 2,
                State(
                    Ship(5, 10, 3, "轻巡"),
                    Ship(5, 10, 2, "驱逐"),
                    Ship(5, 10, 1, "海防")));
            True(normal.OK, "expedition 4 succeeds without sparkle");
            True(!normal.BigSuccess.OK, "normal big success not guaranteed");
            Near(0, normal.BigSuccess.Rate, "normal big success zero");
        }

        static void TestDrumBigSuccess()
        {
            var req = Req(21);
            var state = State(
                Ship(20, 50, 3, "轻巡", drums: 1),
                Ship(20, 50, 2, "驱逐", drums: 1),
                Ship(20, 50, 2, "驱逐", drums: 1),
                Ship(20, 50, 2, "驱逐", drums: 1),
                Ship(20, 50, 2, "驱逐"));
            var result = ExpeditionCheckEvaluator.Evaluate(req, 2, state);
            True(result.OK, "expedition 21 regular check");
            Equal(4, result.Summary.DrumCount, "expedition 21 drum count");
            Equal(4, result.Summary.DrumCarrierCount, "expedition 21 drum carrier count");
            Equal("drum", result.BigSuccess.Kind, "expedition 21 big success kind");
            True(result.BigSuccess.OK, "expedition 21 big success");
            True(result.BigSuccess.RawRate >= 100, "expedition 21 raw rate");
            Equal("鼓4/4", result.BigSuccess.Note, "expedition 21 note");

            var threeDrums = State(
                Ship(20, 50, 3, "轻巡", drums: 1),
                Ship(20, 50, 2, "驱逐", drums: 1),
                Ship(20, 50, 2, "驱逐", drums: 1),
                Ship(20, 50, 2, "驱逐"),
                Ship(20, 50, 2, "驱逐"));
            var partial = ExpeditionCheckEvaluator.Evaluate(req, 2, threeDrums);
            True(partial.OK, "expedition 21 still regular pass with three drums");
            True(!partial.BigSuccess.OK, "expedition 21 partial big success");
            Near(80.81, partial.BigSuccess.Rate, "expedition 21 partial rate", 1e-9);
        }

        static void TestFlagshipBigSuccess()
        {
            var req = Req(101);
            var ships = new[]
            {
                Ship(150, 50, 2, "驱逐", 50, 50, 60, 0),
                Ship(150, 50, 2, "驱逐", 50, 50, 60, 0),
                Ship(150, 50, 2, "驱逐", 50, 50, 60, 0),
                Ship(150, 50, 2, "驱逐", 50, 50, 60, 0),
            };
            var result = ExpeditionCheckEvaluator.Evaluate(req, 2, State(ships));
            True(result.OK, "expedition 101 regular check");
            Equal("flagship", result.BigSuccess.Kind, "expedition 101 kind");
            True(result.BigSuccess.OK, "expedition 101 flagship big success");
            True(result.BigSuccess.RawRate >= 100, "expedition 101 raw rate");
            Equal("旗舰型", result.BigSuccess.Note, "expedition 101 note");
            True(result.BigSuccess.Items.Any(i => i.Label == "无等级高于旗舰的僚舰" && i.OK),
                "flagship higher-level item");

            ships[3] = Ship(160, 50, 2, "驱逐", 50, 50, 60, 0);
            var higher = ExpeditionCheckEvaluator.Evaluate(req, 2, State(ships));
            True(higher.OK, "expedition 101 still regular pass with higher mate");
            True(!higher.BigSuccess.OK, "higher-level mate blocks flagship big success");
            Equal("有高Lv僚舰", higher.BigSuccess.Note, "higher-level note");
        }

        static void TestCompositionAndCve()
        {
            var req43 = Req(43);
            var schemes = ExpeditionCheckEvaluator.CompositionSchemes(req43);
            True(schemes.Count == 8, "expedition 43 known schemes");
            var cve = Ship(60, 50, 7, "大鷹改");
            True(ExpeditionCheckEvaluator.IsCveShip(cve), "CVE detection");
            True(!ExpeditionCheckEvaluator.IsCveShip(Ship(60, 50, 7, "瑞鶴改")), "non-CVE carrier");
            True(ExpeditionCheckEvaluator.SchemeMatches(schemes[0], new[]
            {
                cve, Ship(60, 50, 2, "驱逐"), Ship(60, 50, 2, "驱逐"),
            }), "CVE + two destroyers scheme");
            True(!ExpeditionCheckEvaluator.SchemeMatches(schemes[0], new[]
            {
                cve, Ship(60, 50, 2, "驱逐"),
            }), "incomplete CVE scheme");
            Equal("护卫空母", ExpeditionCheckEvaluator.ShiptypeLabel(27), "CVE label");
            Equal("海防/驱逐2 轻巡1",
                ExpeditionCheckEvaluator.FormatShiptypeRules(new List<ExpeditionShiptypeRule>
                {
                    new ExpeditionShiptypeRule { Shiptype = new[] { 1, 2 }, Count = 2 },
                    new ExpeditionShiptypeRule { Shiptype = new[] { 3 }, Count = 1 },
                }), "scheme format");
        }

        static void TestAllRequirementsWithoutFleet()
        {
            foreach (var req in _requirements)
            {
                foreach (var deck in new[] { 2, 3, 4 })
                {
                    var result = ExpeditionCheckEvaluator.Evaluate(req, deck, new ExpeditionState());
                    True(!result.OK, "empty fleet should fail " + req.ID + "/" + deck);
                    True(result.Missing.Count > 0, "empty fleet missing " + req.ID + "/" + deck);
                    True(result.Items.Count > 0, "empty fleet items " + req.ID + "/" + deck);
                    True(result.BigSuccess != null, "big success exists " + req.ID + "/" + deck);
                    True(result.Summary != null, "summary exists " + req.ID + "/" + deck);
                }
            }
        }

        static void TestPluginMetadata()
        {
            var catalog = new AssemblyCatalog(typeof(ExpeditionCheckPlugin).Assembly);
            using (var container = new CompositionContainer(catalog))
            {
                var plugin = container.GetExports<IPlugin, IPluginMetadata>().Single();
                True(plugin.Metadata.Name == "ExpeditionCheck", "MEF plugin name");
                True(plugin.Metadata.Version == "1.0.4", "MEF plugin version");
                True(plugin.Metadata.Guid == "CB092677-97FF-4265-8E3A-E3DC5B79BCFD", "MEF plugin guid");

                var toolPane = container.GetExports<IToolPane, IPluginMetadata>().Single();
                True(toolPane.Metadata.Name == "ExpeditionCheck", "MEF tool name");
                Equal("远征检查", toolPane.Value.Name, "IToolPane.Name");
                True(toolPane.Value.View != null, "IToolPane.View");
            }
        }

        static void TestPluginAndPageConstruction()
        {
            var plugin = new ExpeditionCheckPlugin();
            Equal("远征检查", plugin.Name, "plugin tool name");
            plugin.Initialize();

            var view = plugin.View.Value as FrameworkElement;
            True(view != null, "tool pane view");
            True(ContainsText(view, "远征检查"), "page title");
            True(!ContainsText(view, "远征数据加载失败"), "not error page");
            view.Measure(new Size(1000, 720));
            view.Arrange(new Rect(0, 0, 1000, 720));
            view.UpdateLayout();

            var pane = view as ExpeditionCheckToolPane;
            True(pane != null, "tool pane type");

            var listScroll = typeof(ExpeditionCheckToolPane)
                .GetField("_listScroll", BindingFlags.Instance | BindingFlags.NonPublic)
                .GetValue(pane) as ScrollViewer;
            var detailScroll = typeof(ExpeditionCheckToolPane)
                .GetField("_detailScroll", BindingFlags.Instance | BindingFlags.NonPublic)
                .GetValue(pane) as ScrollViewer;
            True(listScroll != null && detailScroll != null, "scroll viewers missing");
            True(!listScroll.CanContentScroll, "expedition list should use physical scrolling");
            True(!detailScroll.CanContentScroll, "expedition detail should use physical scrolling");
            True(listScroll.PanningMode == PanningMode.VerticalOnly, "expedition list panning mode");
            True(detailScroll.PanningMode == PanningMode.VerticalOnly, "expedition detail panning mode");

            var openDetail = typeof(ExpeditionCheckToolPane).GetMethod(
                "OpenDetail", BindingFlags.Instance | BindingFlags.NonPublic);
            True(openDetail != null, "detail method");
            openDetail.Invoke(pane, new object[] { Req(1), 2 });
            view.Measure(new Size(1000, 720));
            view.Arrange(new Rect(0, 0, 1000, 720));
            view.UpdateLayout();
            True(ContainsText(view, "常规检查: 未通过"), "detail banner");
            True(ContainsText(view, "大成功判定: 0%"), "detail big success banner");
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

        static void Near(double expected, double? actual, string message, double tolerance = 1e-6)
        {
            True(actual.HasValue, message + " missing value");
            if (Math.Abs(expected - actual.Value) > tolerance)
                throw new Exception("Assertion failed: " + message + " expected " + expected + " actual " + actual.Value);
        }
    }
}
