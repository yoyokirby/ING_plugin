using System;
using System.Collections.Generic;

namespace Sakuno.KanColle.Amatsukaze.Plugin.RoutePrediction
{
    internal static class RoutePredictor
    {
        sealed class Branch
        {
            internal double? Chance;
            internal Dictionary<IPredictedTarget, double?> Reach;
        }

        internal static Prediction Predict(
            RouteMap map,
            RouteFleet fleet,
            IDictionary<string, string> choices,
            int stage)
        {
            if (map == null)
                return new Prediction();

            if (choices == null)
                choices = new Dictionary<string, string>(StringComparer.Ordinal);

            if (stage < 1)
                stage = 1;

            var limit = int.MaxValue;
            if (stage - 1 < map.Breakpoints.Count)
                limit = map.Breakpoints[stage - 1];

            var edges = new List<PredictedEdge>();
            var visible = new HashSet<string>(StringComparer.Ordinal);
            for (var i = 0; i < map.Edges.Count; i++)
            {
                var edge = map.Edges[i];
                if (edge.ID >= limit)
                    continue;

                edges.Add(new PredictedEdge
                {
                    ID = edge.ID,
                    From = edge.From,
                    To = edge.To,
                    Probability = 0,
                });
                visible.Add(edge.To);
            }

            var nodes = new List<PredictedNode>();
            for (var i = 0; i < map.Nodes.Count; i++)
            {
                var source = map.Nodes[i];
                if (!visible.Contains(source.ID))
                    continue;

                var node = new PredictedNode
                {
                    ID = source.ID,
                    X = source.X,
                    Y = source.Y,
                    Type = source.Type,
                    Range = source.Range,
                    Probability = 0,
                };
                node.Enemies.AddRange(source.Enemies);
                nodes.Add(node);
            }

            var prediction = new Prediction
            {
                Nodes = nodes,
                Edges = edges,
            };

            if (fleet == null || fleet.Size == 0)
                return prediction;

            var initial = Visit(
                map,
                fleet,
                choices,
                stage,
                prediction,
                nodes,
                edges,
                new List<string>(),
                1);

            foreach (var pair in initial)
                pair.Key.Probability = pair.Value;

            return prediction;
        }

        static Dictionary<IPredictedTarget, double?> Visit(
            RouteMap map,
            RouteFleet fleet,
            IDictionary<string, string> choices,
            int stage,
            Prediction prediction,
            IList<PredictedNode> nodes,
            IList<PredictedEdge> edges,
            List<string> path,
            double? probability)
        {
            var id = path.Count > 0 ? path[path.Count - 1] : string.Empty;
            var node = FindNode(nodes, id);
            var outgoing = FindOutgoing(edges, id);
            var manual = node != null && node.Type == 91 && outgoing.Count > 1;

            PredictedEdge chosen = null;
            if (manual)
            {
                string chosenID;
                if (choices.TryGetValue(id, out chosenID))
                {
                    for (var i = 0; i < outgoing.Count; i++)
                    {
                        if (outgoing[i].To == chosenID)
                        {
                            chosen = outgoing[i];
                            break;
                        }
                    }
                }
            }

            if (outgoing.Count == 0 || (manual && chosen == null))
            {
                prediction.Paths.Add(new SortiePath
                {
                    Nodes = new List<string>(path),
                    Probability = probability,
                    Pending = manual,
                });

                var end = new Dictionary<IPredictedTarget, double?>();
                if (node != null)
                    end[node] = 1;
                return end;
            }

            RouteDecision decision;
            if (outgoing.Count == 1)
            {
                decision = RouteDecisions.Go(outgoing[0].To, string.Empty);
            }
            else if (chosen != null)
            {
                decision = RouteDecisions.Go(chosen.To, "能动分歧，已选择 " + chosen.To);
            }
            else
            {
                decision = Decide(map.ID, id, fleet, path, stage);
                if (decision == null)
                {
                    var destinations = new string[outgoing.Count];
                    for (var i = 0; i < outgoing.Count; i++)
                        destinations[i] = outgoing[i].To;
                    decision = RouteDecisions.Unknown("暂无带路规则", destinations);
                }
            }

            if (node != null && !string.IsNullOrEmpty(decision.Reason) &&
                !node.Reasons.Contains(decision.Reason))
            {
                node.Reasons.Add(decision.Reason);
            }

            var branches = new List<Branch>();
            for (var i = 0; i < decision.Options.Count; i++)
            {
                var option = decision.Options[i];
                if (option.Probability.HasValue && option.Probability.Value == 0)
                    continue;

                PredictedEdge edge = null;
                for (var j = 0; j < outgoing.Count; j++)
                {
                    if (outgoing[j].To == option.To)
                    {
                        edge = outgoing[j];
                        break;
                    }
                }

                if (edge == null || path.Contains(option.To))
                {
                    throw new InvalidOperationException(
                        "Invalid route " + map.ID + "/" + string.Join("-", path.ToArray()) +
                        " → " + option.To);
                }

                double? branchProbability = null;
                if (probability.HasValue && option.Probability.HasValue)
                    branchProbability = probability.Value * option.Probability.Value;

                var nextPath = new List<string>(path);
                nextPath.Add(option.To);

                var reach = Visit(
                    map,
                    fleet,
                    choices,
                    stage,
                    prediction,
                    nodes,
                    edges,
                    nextPath,
                    branchProbability);
                reach[edge] = 1;

                branches.Add(new Branch
                {
                    Chance = option.Probability,
                    Reach = reach,
                });
            }

            var merged = MergeBranches(branches);
            if (node != null)
                merged[node] = 1;
            return merged;
        }

        static Dictionary<IPredictedTarget, double?> MergeBranches(IList<Branch> branches)
        {
            if (branches.Count == 1)
                return branches[0].Reach;

            var merged = new Dictionary<IPredictedTarget, double?>();
            var targets = new List<IPredictedTarget>();
            var seen = new HashSet<IPredictedTarget>();

            for (var i = 0; i < branches.Count; i++)
            {
                foreach (var target in branches[i].Reach.Keys)
                {
                    if (seen.Add(target))
                        targets.Add(target);
                }
            }

            for (var t = 0; t < targets.Count; t++)
            {
                var target = targets[t];
                var total = 0.0;
                var remaining = 1.0;
                double? common = null;
                var ambiguous = false;

                for (var i = 0; i < branches.Count; i++)
                {
                    var branch = branches[i];
                    double? reach;
                    if (!branch.Reach.TryGetValue(target, out reach))
                        reach = 0;

                    if (!reach.HasValue)
                    {
                        ambiguous = true;
                        break;
                    }

                    if (!branch.Chance.HasValue)
                    {
                        if (!common.HasValue)
                        {
                            common = reach;
                        }
                        else if (Math.Abs(common.Value - reach.Value) > 1e-10)
                        {
                            ambiguous = true;
                            break;
                        }
                    }
                    else
                    {
                        total += branch.Chance.Value * reach.Value;
                        remaining -= branch.Chance.Value;
                    }
                }

                merged[target] = ambiguous
                    ? (double?)null
                    : total + remaining * (common ?? 0);
            }

            return merged;
        }

        static PredictedNode FindNode(IList<PredictedNode> nodes, string id)
        {
            for (var i = 0; i < nodes.Count; i++)
            {
                if (nodes[i].ID == id)
                    return nodes[i];
            }
            return null;
        }

        static List<PredictedEdge> FindOutgoing(IList<PredictedEdge> edges, string id)
        {
            var result = new List<PredictedEdge>();
            for (var i = 0; i < edges.Count; i++)
            {
                if (edges[i].From == id)
                    result.Add(edges[i]);
            }
            return result;
        }

        static RouteDecision Decide(
            string mapID,
            string nodeID,
            RouteFleet fleet,
            List<string> path,
            int stage)
        {
            if (string.IsNullOrEmpty(mapID))
                return null;

            var key = mapID + "/" + nodeID;
            switch (mapID[0])
            {
                case '1':
                    return RouteRulesHome.Decide(key, fleet);
                case '2':
                    return RouteRulesIslands.Decide(key, fleet);
                case '3':
                    return RouteRulesNorth.Decide(key, fleet);
                case '4':
                    return RouteRulesWest.Decide(key, fleet, path);
                case '5':
                    return RouteRulesSouth.Decide(key, fleet, path, stage);
                case '6':
                    return RouteRulesCentral.Decide(key, fleet);
                case '7':
                    return RouteRulesSouthwest.Decide(key, fleet, stage);
                default:
                    return null;
            }
        }
    }
}
