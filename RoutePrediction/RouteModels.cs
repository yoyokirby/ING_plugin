using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;

namespace Sakuno.KanColle.Amatsukaze.Plugin.RoutePrediction
{
    internal sealed class Encounter
    {
        internal int Formation;
        internal List<int> Main = new List<int>();
        internal List<int> Escort = new List<int>();
        internal int Count;
    }

    internal sealed class RouteNode
    {
        internal string ID;
        internal double X;
        internal double Y;
        internal int Type;
        internal List<Encounter> Enemies = new List<Encounter>();
        internal string Range;
    }

    internal sealed class RouteEdge
    {
        internal int ID;
        internal string From = string.Empty;
        internal string To;
    }

    internal sealed class RouteMap
    {
        internal string ID;
        internal double X;
        internal double Y;
        internal List<int> Breakpoints = new List<int>();
        internal List<RouteNode> Nodes = new List<RouteNode>();
        internal List<RouteEdge> Edges = new List<RouteEdge>();

        internal RouteNode FindNode(string id)
        {
            for (var i = 0; i < Nodes.Count; i++)
            {
                if (Nodes[i].ID == id)
                    return Nodes[i];
            }

            return null;
        }
    }

    internal sealed class RouteAtlas
    {
        const string ResourceName = "RoutePrediction.routes.json";

        internal string Source = string.Empty;
        internal string Start = string.Empty;
        internal string End = string.Empty;
        internal readonly Dictionary<string, string> Names =
            new Dictionary<string, string>(StringComparer.Ordinal);
        internal readonly List<RouteMap> Maps = new List<RouteMap>();

        internal static RouteAtlas Load()
        {
            var assembly = typeof(RouteAtlas).Assembly;
            using (var stream = assembly.GetManifestResourceStream(ResourceName))
            {
                if (stream == null)
                    throw new InvalidOperationException("Embedded route atlas resource not found: " + ResourceName);

                using (var reader = new StreamReader(stream))
                    return Parse(reader.ReadToEnd());
            }
        }

        internal static RouteAtlas Parse(string json)
        {
            var root = JObject.Parse(json);
            var atlas = new RouteAtlas();
            atlas.Source = ReadString(root["source"]);
            atlas.Start = ReadString(root["start"]);
            atlas.End = ReadString(root["end"]);

            var names = root["names"] as JObject;
            if (names != null)
            {
                foreach (var property in names.Properties())
                    atlas.Names[property.Name] = ReadString(property.Value);
            }

            var maps = root["maps"] as JArray;
            if (maps != null)
            {
                foreach (var token in maps)
                {
                    var mapToken = token as JObject;
                    if (mapToken == null)
                        continue;

                    var map = new RouteMap
                    {
                        ID = ReadString(mapToken["id"]),
                        X = ReadDouble(mapToken["x"]),
                        Y = ReadDouble(mapToken["y"]),
                    };

                    var breakpoints = mapToken["breakpoints"] as JArray;
                    if (breakpoints != null)
                    {
                        foreach (var breakpoint in breakpoints)
                            map.Breakpoints.Add(ReadInt(breakpoint));
                    }

                    var nodes = mapToken["nodes"] as JArray;
                    if (nodes != null)
                    {
                        foreach (var nodeValue in nodes)
                        {
                            var nodeToken = nodeValue as JObject;
                            if (nodeToken == null)
                                continue;

                            var node = new RouteNode
                            {
                                ID = ReadString(nodeToken["id"]),
                                X = ReadDouble(nodeToken["x"]),
                                Y = ReadDouble(nodeToken["y"]),
                                Type = ReadInt(nodeToken["type"]),
                                Range = ReadString(nodeToken["range"]),
                            };

                            var enemies = nodeToken["enemies"] as JArray;
                            if (enemies != null)
                            {
                                foreach (var enemyValue in enemies)
                                {
                                    var enemyToken = enemyValue as JObject;
                                    if (enemyToken == null)
                                        continue;

                                    var encounter = new Encounter
                                    {
                                        Formation = ReadInt(enemyToken["formation"]),
                                        Count = ReadInt(enemyToken["count"]),
                                    };
                                    ReadIntArray(enemyToken["main"] as JArray, encounter.Main);
                                    ReadIntArray(enemyToken["escort"] as JArray, encounter.Escort);
                                    node.Enemies.Add(encounter);
                                }
                            }

                            map.Nodes.Add(node);
                        }
                    }

                    var edges = mapToken["edges"] as JArray;
                    if (edges != null)
                    {
                        foreach (var edgeValue in edges)
                        {
                            var edgeToken = edgeValue as JObject;
                            if (edgeToken == null)
                                continue;

                            map.Edges.Add(new RouteEdge
                            {
                                ID = ReadInt(edgeToken["id"]),
                                From = ReadString(edgeToken["from"]),
                                To = ReadString(edgeToken["to"]),
                            });
                        }
                    }

                    atlas.Maps.Add(map);
                }
            }

            return atlas;
        }

        internal RouteMap GetMap(string id)
        {
            for (var i = 0; i < Maps.Count; i++)
            {
                if (Maps[i].ID == id)
                    return Maps[i];
            }

            return null;
        }

        static string ReadString(JToken token)
        {
            if (token == null || token.Type == JTokenType.Null)
                return string.Empty;
            return token.ToString();
        }

        static int ReadInt(JToken token)
        {
            int value;
            if (token != null && int.TryParse(token.ToString(), out value))
                return value;
            return 0;
        }

        static double ReadDouble(JToken token)
        {
            double value;
            if (token != null && double.TryParse(
                token.ToString(),
                System.Globalization.NumberStyles.Float,
                System.Globalization.CultureInfo.InvariantCulture,
                out value))
            {
                return value;
            }

            return 0;
        }

        static void ReadIntArray(JArray array, List<int> target)
        {
            if (array == null)
                return;

            foreach (var item in array)
                target.Add(ReadInt(item));
        }
    }

    internal interface IPredictedTarget
    {
        double? Probability { get; set; }
    }

    internal sealed class PredictedNode : IPredictedTarget
    {
        internal string ID;
        internal double X;
        internal double Y;
        internal int Type;
        internal List<Encounter> Enemies = new List<Encounter>();
        internal string Range;
        public double? Probability { get; set; }
        internal readonly List<string> Reasons = new List<string>();
    }

    internal sealed class PredictedEdge : IPredictedTarget
    {
        internal int ID;
        internal string From;
        internal string To;
        public double? Probability { get; set; }
    }

    internal sealed class SortiePath
    {
        internal List<string> Nodes = new List<string>();
        internal double? Probability;
        internal bool Pending;
    }

    internal sealed class Prediction
    {
        internal List<PredictedNode> Nodes = new List<PredictedNode>();
        internal List<PredictedEdge> Edges = new List<PredictedEdge>();
        internal List<SortiePath> Paths = new List<SortiePath>();
    }
}
