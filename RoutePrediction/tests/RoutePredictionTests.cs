using Sakuno.KanColle.Amatsukaze.Extensibility;
using Sakuno.KanColle.Amatsukaze.Plugin.RoutePrediction;
using System;
using System.Collections.Generic;
using System.ComponentModel.Composition;
using System.ComponentModel.Composition.Hosting;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace RoutePredictionTests
{
    internal static class Program
    {
        static readonly Dictionary<string, int> ShipTypes = new Dictionary<string, int>
        {
            { "DE", 1 }, { "DD", 2 }, { "CL", 3 }, { "CLT", 4 }, { "CA", 5 }, { "CAV", 6 },
            { "CVL", 7 }, { "FBB", 8 }, { "BB", 9 }, { "BBV", 10 }, { "CV", 11 }, { "SS", 13 },
            { "AV", 16 }, { "LHA", 17 }, { "CVB", 18 }, { "AS", 20 }, { "CT", 21 }, { "AO", 22 },
        };

        static RouteAtlas _atlas;

        [STAThread]
        static int Main()
        {
            try
            {
                _atlas = RouteAtlas.Load();
                Run();
                Console.WriteLine("RoutePrediction tests passed.");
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
            Test1_1();
            Test1_2_1_5_1_6();
            Test2_5_Boundaries();
            Test2_4_IndependentChances();
            Test3_2_RadarAndSpeed();
            TestReducedHQCorrection();
            Test6_2_UnknownScout();
            TestEveryStageTerminates();
            Test4_5_ManualBranches();
            Test5_4_5_5();
            Test5_6_Stages();
            Test6_4_6_5_Origins();
            Test7_1_7_3();
            TestTopologyAndRules();
            TestLoSFormula();
            TestDisplayAndChart();
            TestPluginMetadata();
            TestPluginAndPageConstruction();
            TestChartRendering();
        }

        static RouteMap Map(string id)
        {
            var map = _atlas.GetMap(id);
            True(map != null, "map " + id);
            return map;
        }

        static RouteFleet Fleet(string types, int speed = 10, double[] scores = null)
        {
            if (scores == null)
                scores = new double[] { 40, 80, 100, 120 };

            var ships = new List<RouteShip>();
            foreach (var type in types.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries))
            {
                True(ShipTypes.ContainsKey(type), "ship type " + type);
                ships.Add(new RouteShip
                {
                    Name = type,
                    Type = ShipTypes[type],
                    Speed = speed,
                    Equipment = new List<RouteEquipment>(),
                });
            }

            return new RouteFleet(ships, scores);
        }

        static PredictedNode Node(Prediction prediction, string id)
        {
            var node = prediction.Nodes.FirstOrDefault(n => n.ID == id);
            True(node != null, "node " + id);
            return node;
        }

        static PredictedEdge Edge(Prediction prediction, string from, string to)
        {
            var edge = prediction.Edges.FirstOrDefault(e => e.From == from && e.To == to);
            True(edge != null, "edge " + from + "->" + to);
            return edge;
        }

        static void Test1_1()
        {
            var solo = RoutePredictor.Predict(Map("1-1"), Fleet("DD"), null, 1);
            Near(solo.Edges.First(e => e.To == "C").Probability.Value, 0.8, "1-1 solo C");
            Near(Node(solo, "A").Probability.Value, 1, "1-1 solo A");

            var full = RoutePredictor.Predict(Map("1-1"), Fleet("CL DD DD DD DD DD"), null, 1);
            var paths = full.Paths.Select(p =>
                string.Join("-", p.Nodes.ToArray()) + ":" +
                p.Probability.Value.ToString("0.##", CultureInfo.InvariantCulture)).OrderBy(s => s).ToArray();
            Sequence(paths, new[] { "1-A-B:0.45", "1-A-C:0.55" }, "1-1 full paths");
        }

        static void Test1_2_1_5_1_6()
        {
            var fast = RoutePredictor.Predict(Map("1-2"), Fleet("CVL DD DD DD DD"), null, 1);
            Equal(1, fast.Paths.Count, "1-2 path count");
            Equal("1|A|E", string.Join("|", fast.Paths[0].Nodes.ToArray()), "1-2 fast path");
            Near(fast.Paths[0].Probability.Value, 1, "1-2 fast probability");

            var low = RoutePredictor.Predict(Map("1-2"), Fleet("CVL DD DD DD DD", 5), null, 1);
            Near(Edge(low, "A", "E").Probability.Value, 0.65, "1-2 low E");

            var asw = RoutePredictor.Predict(Map("1-5"), Fleet("DE DE DE DE"), null, 1);
            Near(Node(asw, "J").Probability.Value, 1, "1-5 J");

            var m = RoutePredictor.Predict(Map("1-6"),
                Fleet("CL DD DD DD DD DD", 10, new double[] { 0, 0, 29, 0 }), null, 1);
            Near(Edge(m, "G", "F").Probability.Value, 1, "1-6 G-F");

            var upper = RoutePredictor.Predict(Map("1-6"),
                Fleet("CA CL DD DD DD DD", 10, new double[] { 0, 0, 29, 0 }), null, 1);
            True(!Edge(upper, "M", "J").Probability.HasValue, "1-6 M-J unknown");
        }

        static void Test2_5_Boundaries()
        {
            var cases = new[]
            {
                new[] { 30.99, 0.0 }, new[] { 31.0, 0.35 }, new[] { 32.99, 0.35 },
                new[] { 33.0, 0.65 }, new[] { 33.99, 0.65 }, new[] { 34.0, 1.0 },
            };
            foreach (var item in cases)
            {
                var result = RoutePredictor.Predict(
                    Map("2-5"),
                    Fleet("CV CVL CL DD DD DD", 10, new double[] { item[0], 99, 99, 99 }),
                    null, 1);
                Near(Node(result, "I").Probability.Value, 1, "2-5 I " + item[0]);
                Near(Edge(result, "I", "O").Probability.Value, item[1], "2-5 I-O " + item[0]);
                True(result.Paths.All(p => string.Join(string.Empty, p.Nodes.Take(4).ToArray()) == "1CEI"),
                    "2-5 C E I prefix " + item[0]);
            }
            var other = RoutePredictor.Predict(Map("2-5"), Fleet("CA CL DD DD DD DD"), null, 1);
            Sequence(other.Paths[0].Nodes, new[] { "1", "B", "F", "E", "I", "O" }, "2-5 other path");
        }

        static void Test2_4_IndependentChances()
        {
            var result = RoutePredictor.Predict(Map("2-4"), Fleet("CV CV CVL CL DD DD"), null, 1);
            var reach = Node(result, "F").Probability.Value;
            True(reach > 0, "2-4 F reachable");
            Near(Edge(result, "F", "J").Probability.Value / reach, 0.9375, "2-4 F-J ratio");
        }

        static void Test3_2_RadarAndSpeed()
        {
            var cases = new[]
            {
                new { Speed = 10, Ships = 1, ViaE = 0.0, ViaH = 0.65 },
                new { Speed = 15, Ships = 1, ViaE = 0.4, ViaH = 0.0 },
                new { Speed = 20, Ships = 1, ViaE = 0.4, ViaH = 0.0 },
                new { Speed = 20, Ships = 4, ViaE = 1.0, ViaH = 0.0 },
                new { Speed = 15, Ships = 0, ViaE = 0.0, ViaH = 1.0 },
            };
            foreach (var item in cases)
            {
                var fleet = Fleet("CL DD DD DD DD DD", item.Speed);
                for (var i = 0; i < item.Ships; i++)
                {
                    fleet.Ships[i].Equipment = new List<RouteEquipment>
                    {
                        new RouteEquipment { ID = 27, Type = 12 },
                        new RouteEquipment { ID = 27, Type = 12 },
                        new RouteEquipment { ID = 27, Type = 12 },
                        new RouteEquipment { ID = 27, Type = 12 },
                    };
                }
                var result = RoutePredictor.Predict(Map("3-2"), new RouteFleet(fleet.Ships, fleet.Scores), null, 1);
                Near(Node(result, "E").Probability.Value, item.ViaE, "3-2 E " + item.Speed + "/" + item.Ships);
                Near(Node(result, "H").Probability.Value, item.ViaH, "3-2 H " + item.Speed + "/" + item.Ships);
                Near(Node(result, "L").Probability.Value, 1, "3-2 L " + item.Speed + "/" + item.Ships);
            }
        }

        static void TestReducedHQCorrection()
        {
            var ships = Fleet("DD DD DD DD", 10, new double[] { 22, 22, 22, 22 }).Ships;
            var reduced = new RouteFleet(ships, new double[] { 22, 22, 22, 22 }, 6);
            var plain = new RouteFleet(ships, new double[] { 22, 22, 22, 22 });
            Near(Edge(RoutePredictor.Predict(Map("3-5"), reduced, null, 1), "G", "K").Probability.Value, 1, "3-5 reduced");
            Near(Edge(RoutePredictor.Predict(Map("3-5"), plain, null, 1), "G", "I").Probability.Value, 1, "3-5 plain");

            var standard = new RouteFleet(
                Fleet("BB BB CA DD DD DD").Ships,
                new double[] { 34, 34, 34, 34 },
                6);
            Near(Edge(RoutePredictor.Predict(Map("3-5"), standard, null, 1), "H", "J").Probability.Value, 1, "3-5 H-J");
        }

        static void Test6_2_UnknownScout()
        {
            var result = RoutePredictor.Predict(Map("6-2"),
                Fleet("FBB CV CA CL DD DD", 10, new double[] { 10, 20, 44, 70 }), null, 1);
            Equal(2, result.Paths.Count, "6-2 path count");
            True(result.Paths.All(p => !p.Probability.HasValue), "6-2 path unknown");
            True(!Node(result, "I").Probability.HasValue, "6-2 I unknown");
            Near(Node(result, "K").Probability.Value, 1, "6-2 K certain");

            var subs = RoutePredictor.Predict(Map("7-1"), Fleet("SS SS SS SS SS"), null, 1);
            True(!Node(subs, "D").Probability.HasValue, "7-1 D unknown");
            Near(Edge(subs, "C", "E").Probability.Value, 1, "7-1 C-E");
        }

        static void TestEveryStageTerminates()
        {
            var groups = new[]
            {
                "DD", "DE DE DE DE", "CL DD DD DD DD", "SS SS SS SS SS AS",
                "FBB FBB CV CL DD DD", "CV CVL CL DD DD DD", "CA CAV DD DD CL AV",
                "CV CV CV CV CV CV",
            };

            foreach (var map in _atlas.Maps)
            {
                for (var stage = 1; stage <= map.Breakpoints.Count + 1; stage++)
                {
                    var choices = new Dictionary<string, string>(StringComparer.Ordinal);
                    var layout = RoutePredictor.Predict(map, null, choices, stage);
                    foreach (var node in layout.Nodes.Where(n => n.Type == 91))
                    {
                        var next = layout.Edges.FirstOrDefault(e => e.From == node.ID);
                        if (next != null)
                            choices[node.ID] = next.To;
                    }

                    foreach (var types in groups)
                    {
                        foreach (var speed in new[] { 5, 10, 15, 20 })
                        {
                            var result = RoutePredictor.Predict(map, Fleet(types, speed), choices, stage);
                            var context = map.ID + " stage " + stage + " " + types + " speed " + speed;
                            True(result.Paths.Count > 0, context + " no paths");
                            foreach (var path in result.Paths)
                            {
                                True(!path.Pending, context + " pending");
                                Equal(path.Nodes.Count, path.Nodes.Distinct().Count(), context + " loop");
                                True(!layout.Edges.Any(e => e.From == path.Nodes[path.Nodes.Count - 1]),
                                    context + " path not terminal");
                            }
                            foreach (var edge in result.Edges)
                            {
                                True(!edge.Probability.HasValue ||
                                     (edge.Probability.Value >= 0 && edge.Probability.Value <= 1 + 1e-10),
                                    context + " edge probability");
                            }
                            foreach (var node in result.Nodes)
                            {
                                True(!node.Probability.HasValue ||
                                     (node.Probability.Value >= 0 && node.Probability.Value <= 1 + 1e-10),
                                    context + " node probability");
                                True(!node.Reasons.Contains("暂无带路规则"), context + " missing handler");
                            }
                            if (result.Paths.All(p => p.Probability.HasValue))
                            {
                                var sum = result.Paths.Sum(p => p.Probability.Value);
                                Near(sum, 1, context + " path probability sum");
                            }
                        }
                    }
                }
            }
        }

        static void Test4_5_ManualBranches()
        {
            var fleet = Fleet("FBB FBB CV CL DD DD");
            var waiting = RoutePredictor.Predict(Map("4-5"), fleet, null, 1);
            var terminals = waiting.Paths.Select(p => p.Nodes[p.Nodes.Count - 1]).OrderBy(s => s).ToArray();
            Sequence(terminals, new[] { "A", "C" }, "4-5 pending terminals");
            True(waiting.Paths.All(p => p.Pending && p.Probability.HasValue &&
                Math.Abs(p.Probability.Value - 0.5) < 1e-10), "4-5 pending probability");

            var choices = new Dictionary<string, string>(StringComparer.Ordinal)
            {
                { "A", "D" }, { "C", "F" }, { "I", "J" },
            };
            var result = RoutePredictor.Predict(Map("4-5"), fleet, choices, 1);
            Near(Node(result, "H").Probability.Value, 1, "4-5 H");
            var routes = result.Paths.Select(p => string.Join(string.Empty, p.Nodes.ToArray())).OrderBy(s => s).ToArray();
            Sequence(routes, new[] { "1ADHKT", "1CFIJHT" }, "4-5 routes");
            True(result.Paths.All(p => p.Probability.HasValue && !p.Pending &&
                Math.Abs(p.Probability.Value - 0.5) < 1e-10), "4-5 route probability");

            choices["C"] = "D";
            var both = RoutePredictor.Predict(Map("4-5"), fleet, choices, 1);
            Near(Edge(both, "D", "H").Probability.Value, 1, "4-5 D-H");
            Near(Node(both, "K").Probability.Value, 1, "4-5 K");
            Near(Node(both, "T").Probability.Value, 1, "4-5 T");
        }

        static void Test5_4_5_5()
        {
            var baseFleet = Fleet("CA CA CL DD DD AO");
            baseFleet.Ships[0].Equipment = new List<RouteEquipment>
            {
                new RouteEquipment { ID = 75 }, new RouteEquipment { ID = 75 }, new RouteEquipment { ID = 68 },
            };
            baseFleet.Ships[1].Equipment = new List<RouteEquipment>
            {
                new RouteEquipment { ID = 75 }, new RouteEquipment { ID = 68 },
            };

            Func<string, Prediction> run = id => RoutePredictor.Predict(
                Map(id), new RouteFleet(baseFleet.Ships, baseFleet.Scores), null, 1);
            Near(Node(run("5-4"), "B").Probability.Value, 0, "5-4 B before drums");
            baseFleet.Ships[2].Equipment = new List<RouteEquipment> { new RouteEquipment { ID = 75 } };
            Near(Node(run("5-4"), "B").Probability.Value, 1, "5-4 B after drums");
            baseFleet.Ships[3].Equipment = new List<RouteEquipment> { new RouteEquipment { ID = 75 } };
            baseFleet.Ships[3].Type = 11;
            Sequence(run("5-5").Paths[0].Nodes,
                new[] { "1", "A", "C", "E", "G", "I", "M", "L", "N", "O", "S" }, "5-5 loop route");
        }

        static void Test5_6_Stages()
        {
            var fleet = Fleet("FBB CV CL DD DD DD");
            var choices = new Dictionary<string, string>(StringComparer.Ordinal)
            {
                { "I", "O" }, { "O", "Q" },
            };
            Func<int, Prediction> phase = stage => RoutePredictor.Predict(Map("5-6"), fleet, choices, stage);

            True(phase(1).Nodes.All(n => n.ID != "2"), "5-6 stage 1 no node 2");
            True(phase(1).Edges.All(e => e.ID < 18), "5-6 stage 1 edges");
            Sequence(phase(3).Paths[0].Nodes, new[] { "2", "I", "O", "Q", "Q2" }, "5-6 stage 3");
            Sequence(phase(4).Paths[0].Nodes,
                new[] { "2", "I", "O", "Q", "W", "X", "Z" }, "5-6 stage 4");
        }

        static void Test6_4_6_5_Origins()
        {
            var fleet = Fleet("CL BB BB AV DD DD", 5);
            Equal("2", RoutePredictor.Predict(Map("6-4"), fleet, null, 1).Paths[0].Nodes[0], "6-4 origin");
            fleet.Ships[1].Name = "長門改二";
            fleet.Ships[2].Name = "陸奥改二";
            fleet.Ships[3].Name = "秋津洲改";
            Sequence(RoutePredictor.Predict(Map("6-4"), fleet, null, 1).Paths[0].Nodes,
                new[] { "1", "A", "D", "C", "F", "N" }, "6-4 special route");

            var light = Fleet("CL CA CA DD DD DD");
            Equal("B", RoutePredictor.Predict(Map("6-4"), light, null, 1).Paths[0].Nodes[1], "6-4 light");
            var southern = RoutePredictor.Predict(Map("6-5"), light, null, 1);
            Sequence(southern.Paths[0].Nodes,
                new[] { "2", "B", "F", "I", "J", "M" }, "6-5 route");
            Near(Node(southern, "1").Probability.Value, 0, "6-5 node 1");
        }

        static void Test7_1_7_3()
        {
            Sequence(RoutePredictor.Predict(Map("7-1"), Fleet("CL DD DD DD DD"), null, 1).Paths[0].Nodes,
                new[] { "1", "D", "E", "G", "H", "K" }, "7-1 route");
            var fleet = Fleet("CA CA DD DD DD");
            fleet.Ships[0].Name = "羽黒改二";
            fleet.Ships[1].Name = "足柄改二";
            fleet.Ships[2].Name = "神風改";
            var start = RoutePredictor.Predict(Map("7-3"), fleet, null, 1);
            True(start.Nodes.All(n => n.ID != "P"), "7-3 stage 1 no P");
            Sequence(RoutePredictor.Predict(Map("7-3"), fleet, null, 2).Paths[0].Nodes,
                new[] { "1", "A", "C", "I", "M", "P" }, "7-3 phase 2");
        }

        static void TestTopologyAndRules()
        {
            Equal(37, _atlas.Maps.Count, "atlas map count");
            var branches = 0;
            var manual = 0;
            var origins = 0;

            foreach (var map in _atlas.Maps)
            {
                var ids = new HashSet<string>(map.Nodes.Select(n => n.ID), StringComparer.Ordinal);
                Equal(map.Nodes.Count, ids.Count, map.ID + " duplicate node ids");
                foreach (var edge in map.Edges)
                {
                    True(string.IsNullOrEmpty(edge.From) || ids.Contains(edge.From), map.ID + " edge source");
                    True(ids.Contains(edge.To), map.ID + " edge target");
                }
                if (map.Edges.Count(e => string.IsNullOrEmpty(e.From)) > 1)
                    origins++;

                var empty = RoutePredictor.Predict(map, null, null, map.Breakpoints.Count + 1);
                True(empty.Paths.Count == 0, map.ID + " empty paths");
                foreach (var node in empty.Nodes)
                {
                    if (map.Edges.Count(e => e.From == node.ID) > 1)
                    {
                        if (node.Type == 91)
                            manual++;
                        else
                            branches++;
                    }
                    if (new[] { 0, 2, 3, 6, 8, 9, 90, 91 }.Contains(node.Type))
                        True(node.Enemies.Count == 0, map.ID + node.ID + " stray encounters");
                    if (node.Type == 5)
                        True(node.Enemies.Count > 0, map.ID + node.ID + " boss encounters");
                    foreach (var encounter in node.Enemies)
                    {
                        True(encounter.Count > 0 && encounter.Main.Count > 0, map.ID + node.ID + " encounter");
                        foreach (var ship in encounter.Main.Concat(encounter.Escort))
                            True(_atlas.Names.ContainsKey(ship.ToString(CultureInfo.InvariantCulture)),
                                map.ID + node.ID + " missing enemy name " + ship);
                    }
                }
            }

            Equal(209, branches, "branch count");
            Equal(12, manual, "manual count");
            Equal(3, origins, "origin count");

            foreach (var map in _atlas.Maps)
            {
                for (var stage = 1; stage <= map.Breakpoints.Count + 1; stage++)
                {
                    var choices = new Dictionary<string, string>(StringComparer.Ordinal);
                    var limit = stage - 1 < map.Breakpoints.Count ? map.Breakpoints[stage - 1] : int.MaxValue;
                    foreach (var node in map.Nodes.Where(n => n.Type == 91))
                    {
                        var edge = map.Edges.FirstOrDefault(e => e.From == node.ID && e.ID < limit);
                        if (edge != null)
                            choices[node.ID] = edge.To;
                    }
                    var result = RoutePredictor.Predict(map, Fleet("CV CVL CL DD DD DD"), choices, stage);
                    True(result.Nodes.All(n => !n.Reasons.Contains("暂无带路规则")),
                        map.ID + " stage " + stage + " missing handler");
                    True(result.Paths.Count > 0, map.ID + " stage " + stage + " no paths");
                }
            }
        }

        static void TestLoSFormula()
        {
            Near(RouteLoS.CalculateHQPenalty(80, 40), 32, "HQ penalty 0.4");
            Near(RouteLoS.CalculateHQPenalty(80, 35), 28, "HQ penalty 0.35");
            Near(RouteLoS.CalculateCorrection(80), -2, "HQ correction");
            var scores = RouteLoS.CalculateScores(36, 0, 6, 80);
            Near(scores[0], 4, "score coefficient 1");

            var fleet = Fleet("CL DD DD DD DD DD", 10);
            fleet.Ships[0].Equipment = new List<RouteEquipment>
            {
                new RouteEquipment { ID = 27, Type = 12 }, new RouteEquipment { ID = 27, Type = 12 },
                new RouteEquipment { ID = 27, Type = 12 }, new RouteEquipment { ID = 27, Type = 12 },
            };
            RouteFleet counted = new RouteFleet(fleet.Ships, fleet.Scores);
            Equal(1, counted.Radar, "radar ship count");
            Equal(0, counted.Drums, "drums count");
            Equal(0, counted.Landing, "landing count");
        }

        static void TestDisplayAndChart()
        {
            Equal("能动分歧", RouteDisplay.NodeType(91), "node type 91");
            Equal("93.75%", RouteDisplay.Probability(0.9375), "probability text");
            Equal("未知", RouteDisplay.Probability(null), "probability unknown");
            Equal("<0.01%", RouteDisplay.Probability(0.000001), "probability tiny");
            Equal(2, RouteDisplay.StageFor(Map("7-3"), true, 1), "stage cleared");
            Equal(3, RouteDisplay.StageFor(Map("5-6"), false, 2), "stage extra unlock");

            var encounter = Map("1-1").Nodes.First(n => n.ID == "C").Enemies.First(e => e.Main.Count == 4);
            Equal("軽巡ホ級、駆逐ハ級、駆逐ロ級 ×2",
                RouteDisplay.FleetNames(encounter.Main, _atlas.Names), "enemy fleet names");

            var expectedIcons = new Dictionary<int, string>
            {
                { 0, "start_1" }, { 2, "resource" }, { 3, "vortex" }, { 4, "battle" }, { 5, "boss" },
                { 6, "landing" }, { 7, "air_battle" }, { 8, "port" }, { 9, "resource" },
                { 10, "air_strike" }, { 11, "night" }, { 12, "night_to_day" }, { 13, "map_main_17" },
                { 14, "empty" }, { 15, "map_main_18" }, { 90, "empty" }, { 91, "empty" }, { -1, "unknown" },
            };
            foreach (var pair in expectedIcons)
            {
                Equal("icons/node/" + pair.Value + ".png", RouteDisplay.NodeIcon(pair.Key, "1"),
                    "icon " + pair.Key);
            }
            Equal("icons/node/unknown.png", RouteDisplay.NodeIcon(999, "2"), "unknown icon");
            var view56 = RouteChartLayoutBuilder.Layout(RoutePredictor.Predict(Map("5-6"), null, null, 4), 320);
            Equal("icons/node/start_2.png", view56.Nodes.First(n => n.ID == "2").Icon, "second start icon");
            Equal("icons/node/battle.png", view56.Nodes.First(n => n.ID == "Q2").Icon, "Q2 icon");

            var busy = RouteChartLayoutBuilder.Layout(
                RoutePredictor.Predict(Map("2-4"), Fleet("CV CVL CL DD DD DD"), null, 1), 320);
            Equal(10, busy.Labels.Count, "2-4 fork labels");

            foreach (var map in _atlas.Maps)
            {
                var preview = RoutePredictor.Predict(map, Fleet("CV CVL CL DD DD DD"), null,
                    map.Breakpoints.Count + 1);
                foreach (var width in new[] { 300.0, 320.0, 360.0, 720.0 })
                {
                    var view = RouteChartLayoutBuilder.Layout(preview, width);
                    foreach (var node in view.Nodes)
                    {
                        Equal(node.ID, RouteChartLayoutBuilder.NearestNode(view.Nodes, node.X, node.Y),
                            map.ID + "/" + node.ID + " center selectable");
                        Equal(node.ID, RouteChartLayoutBuilder.NearestNode(view.Nodes, node.IDX, node.IDY),
                            map.ID + "/" + node.ID + " id selectable");
                        True(node.IDX >= 6 && node.IDX <= width - 6, map.ID + "/" + node.ID + " id x bounds");
                        True(node.IDY >= 7 && node.IDY <= width * 0.6 - 7,
                            map.ID + "/" + node.ID + " id y bounds");
                        True(!view.Labels.Any(l =>
                            Math.Abs(l.X - node.IDX) < l.Width / 2 + 5 && Math.Abs(l.Y - node.IDY) < 14),
                            map.ID + "/" + node.ID + " id label overlap");
                        Near(node.X, node.Model.X * width / 1200.0, map.ID + "/" + node.ID + " x scale");
                    }
                    Equal(string.Empty, RouteChartLayoutBuilder.NearestNode(view.Nodes, 0, 0),
                        map.ID + " nearest empty");
                    foreach (var label in view.Labels)
                    {
                        True(label.X >= label.Width / 2 && label.X + label.Width / 2 <= width,
                            map.ID + " label x bounds");
                        foreach (var node in view.Nodes)
                        {
                            True(Math.Abs(node.X - label.X) > node.Radius + label.Width / 2 ||
                                Math.Abs(node.Y - label.Y) > node.Radius + 8,
                                map.ID + " label node overlap");
                        }
                    }
                    if (map.ID == "1-1")
                    {
                        Sequence(view.Labels.Select(l => l.Text).OrderBy(s => s).ToArray(),
                            new[] { "45%", "55%" }, "1-1 labels");
                    }
                }
            }
        }

        static void TestPluginMetadata()
        {
            var catalog = new AssemblyCatalog(typeof(RoutePredictionPlugin).Assembly);
            using (var container = new CompositionContainer(catalog))
            {
                var plugin = container.GetExports<IPlugin, IPluginMetadata>().Single();
                True(plugin.Metadata.Name == "RoutePrediction", "MEF plugin name");
                True(plugin.Metadata.Version == "1.0.2", "MEF plugin version");
                True(plugin.Metadata.Guid == "2C53FDAE-13CF-4148-80D1-457B4A833C53", "MEF plugin guid");

                var toolPane = container.GetExports<IToolPane, IPluginMetadata>().Single();
                True(toolPane.Metadata.Name == "RoutePrediction", "MEF tool name");
                Equal("航线预测", toolPane.Value.Name, "IToolPane.Name");
                True(toolPane.Value.View != null, "IToolPane.View");
            }
        }

        static void TestPluginAndPageConstruction()
        {
            var plugin = new RoutePredictionPlugin();
            Equal("航线预测", plugin.Name, "plugin tool name");
            plugin.Initialize();

            var view = plugin.View.Value as FrameworkElement;
            True(view != null, "tool pane view");
            True(ContainsText(view, "航线预测"), "main page title");
            True(!ContainsText(view, "航线数据读取失败"), "main page not error page");

            view.Measure(new Size(1200, 720));
            view.Arrange(new Rect(0, 0, 1200, 720));
            view.UpdateLayout();
        }

        static void TestChartRendering()
        {
            True(RouteNodeIconCache.Get("icons/node/boss.png") != null, "embedded boss icon");
            var chart = new RouteChartControl
            {
                Prediction = RoutePredictor.Predict(Map("1-1"), Fleet("CL DD DD DD DD DD"), null, 1),
                Selected = "A",
            };
            chart.Measure(new Size(600, 360));
            chart.Arrange(new Rect(0, 0, 600, 360));
            chart.UpdateLayout();
            var bitmap = new RenderTargetBitmap(600, 360, 96, 96, PixelFormats.Pbgra32);
            bitmap.Render(chart);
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

        static void Near(double expected, double? actual, string message, double tolerance = 1e-9)
        {
            True(actual.HasValue, message + " missing value");
            if (Math.Abs(expected - actual.Value) > tolerance)
                throw new Exception("Assertion failed: " + message + " expected " + expected + " actual " + actual.Value);
        }

        static void Sequence<T>(IEnumerable<T> expected, IEnumerable<T> actual, string message)
        {
            var a = expected.ToArray();
            var b = actual.ToArray();
            if (a.Length != b.Length || a.Where((item, index) => !EqualityComparer<T>.Default.Equals(item, b[index])).Any())
            {
                throw new Exception(
                    "Assertion failed: " + message + " expected [" + string.Join(", ", a.Select(x => x.ToString()).ToArray()) +
                    "] actual [" + string.Join(", ", b.Select(x => x.ToString()).ToArray()) + "]");
            }
        }
    }
}
