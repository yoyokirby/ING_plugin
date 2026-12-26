using System;
using System.Collections.Generic;

namespace Sakuno.KanColle.Amatsukaze.Plugin.RoutePrediction
{
    internal sealed class RouteChartNode
    {
        internal string ID;
        internal string Icon;
        internal double X;
        internal double Y;
        internal double Radius;
        internal double IDX;
        internal double IDY;
        internal PredictedNode Model;
    }

    internal sealed class RouteChartLine
    {
        internal RouteChartNode From;
        internal RouteChartNode To;
        internal double? Probability;
    }

    internal sealed class RouteChartLabel
    {
        internal double X;
        internal double Y;
        internal double AnchorX;
        internal double AnchorY;
        internal string Text;
        internal double Width;
        internal bool Unknown;
    }

    internal sealed class RouteChartLayout
    {
        internal readonly List<RouteChartNode> Nodes = new List<RouteChartNode>();
        internal readonly List<RouteChartLine> Lines = new List<RouteChartLine>();
        internal readonly List<RouteChartLabel> Labels = new List<RouteChartLabel>();
    }

    internal static class RouteChartLayoutBuilder
    {
        static readonly double[] IDAngles =
        {
            -2, -6, 2, 6, -4, 4, 0, 8, -3, -5, 3, 5, -1, -7, 1, 7,
        };

        internal static double IDHalfWidth(string id)
        {
            return string.IsNullOrEmpty(id) || id.Length > 1 ? 8 : 5;
        }

        internal static string NearestNode(IList<RouteChartNode> nodes, double x, double y)
        {
            var nearest = string.Empty;
            var distance = 24.0;
            for (var i = 0; i < nodes.Count; i++)
            {
                var node = nodes[i];
                if (Math.Abs(node.IDX - x) < IDHalfWidth(node.ID) &&
                    Math.Abs(node.IDY - y) < 7)
                    return node.ID;

                var dx = node.X - x;
                var dy = node.Y - y;
                var delta = Math.Sqrt(dx * dx + dy * dy);
                if (delta < distance)
                {
                    nearest = node.ID;
                    distance = delta;
                }
            }
            return nearest;
        }

        internal static RouteChartLayout Layout(Prediction result, double width)
        {
            var view = new RouteChartLayout();
            if (result == null || width <= 0)
                return view;

            for (var i = 0; i < result.Nodes.Count; i++)
            {
                var model = result.Nodes[i];
                var x = model.X * width / 1200.0;
                var y = model.Y * width / 1200.0;
                view.Nodes.Add(new RouteChartNode
                {
                    ID = model.ID,
                    Model = model,
                    Icon = RouteDisplay.NodeIcon(model.Type, model.ID),
                    X = x,
                    Y = y,
                    IDX = x,
                    IDY = y,
                    Radius = Math.Min(14, Math.Max(9, width / 38.0)),
                });
            }

            for (var i = 0; i < view.Nodes.Count; i++)
            {
                var node = view.Nodes[i];
                for (var j = 0; j < view.Nodes.Count; j++)
                {
                    var other = view.Nodes[j];
                    if (node == other)
                        continue;

                    var dx = node.X - other.X;
                    var dy = node.Y - other.Y;
                    node.Radius = Math.Min(node.Radius, Math.Sqrt(dx * dx + dy * dy) / 2 - 0.5);
                }

                for (var j = 0; j < result.Edges.Count; j++)
                {
                    var edge = result.Edges[j];
                    if (edge.From != node.ID)
                        continue;

                    var to = FindNode(view.Nodes, edge.To);
                    if (to != null)
                    {
                        view.Lines.Add(new RouteChartLine
                        {
                            From = node,
                            To = to,
                            Probability = edge.Probability,
                        });
                    }
                }
            }

            for (var i = 0; i < view.Lines.Count; i++)
            {
                var line = view.Lines[i];
                if (line.Probability.HasValue && line.Probability.Value == 0)
                    continue;

                var hasPeer = false;
                for (var j = 0; j < view.Lines.Count; j++)
                {
                    var other = view.Lines[j];
                    if (other == line || other.From != line.From)
                        continue;
                    if (!other.Probability.HasValue || other.Probability.Value != 0)
                    {
                        hasPeer = true;
                        break;
                    }
                }
                if (!hasPeer)
                    continue;

                var text = !line.Probability.HasValue ? "?" : RouteDisplay.Probability(line.Probability);
                var w = text.Length * 6 + 8;
                var dx = line.To.X - line.From.X;
                var dy = line.To.Y - line.From.Y;
                var angle = Math.Atan2(dy, dx);
                var anchorX = (line.From.X + line.To.X) / 2;
                var anchorY = (line.From.Y + line.To.Y) / 2;
                RouteChartLabel backup = null;
                var found = false;

                for (double r = 0; r < width && !found; r += 9)
                {
                    var steps = r == 0 ? 1 : 16;
                    for (var step = 0; step < steps; step++)
                    {
                        var theta = angle + Math.PI / 2 +
                            (step % 2) * Math.PI +
                            Math.Floor(step / 2.0) * Math.PI / 8;
                        var x = anchorX + r * Math.Cos(theta);
                        var y = anchorY + r * Math.Sin(theta);
                        if (x < w / 2 + 1 || x > width - w / 2 - 1 || y < 9 || y > width * 0.6 - 9)
                            continue;

                        var blockedByNode = false;
                        for (var n = 0; n < view.Nodes.Count; n++)
                        {
                            var node = view.Nodes[n];
                            if (Math.Abs(node.X - x) <= node.Radius + w / 2 + 2 &&
                                Math.Abs(node.Y - y) <= node.Radius + 10)
                            {
                                blockedByNode = true;
                                break;
                            }
                        }
                        if (blockedByNode)
                            continue;

                        var blockedByLabel = false;
                        for (var l = 0; l < view.Labels.Count; l++)
                        {
                            var label = view.Labels[l];
                            if (Math.Abs(label.X - x) <= (label.Width + w) / 2 + 2 &&
                                Math.Abs(label.Y - y) <= 19)
                            {
                                blockedByLabel = true;
                                break;
                            }
                        }
                        if (blockedByLabel)
                            continue;

                        var candidate = new RouteChartLabel
                        {
                            X = x,
                            Y = y,
                            AnchorX = anchorX,
                            AnchorY = anchorY,
                            Width = w,
                            Text = text,
                            Unknown = !line.Probability.HasValue,
                        };

                        if (backup == null)
                            backup = candidate;

                        var leaderThroughNode = false;
                        if (r > 0)
                        {
                            for (var n = 0; n < view.Nodes.Count; n++)
                            {
                                var node = view.Nodes[n];
                                var t = ((node.X - anchorX) * (x - anchorX) +
                                         (node.Y - anchorY) * (y - anchorY)) / (r * r);
                                if (t > 0 && t < 1)
                                {
                                    var nx = node.X - anchorX - t * (x - anchorX);
                                    var ny = node.Y - anchorY - t * (y - anchorY);
                                    if (Math.Sqrt(nx * nx + ny * ny) < node.Radius)
                                    {
                                        leaderThroughNode = true;
                                        break;
                                    }
                                }
                            }
                        }
                        if (leaderThroughNode)
                            continue;

                        backup = candidate;
                        found = true;
                        break;
                    }

                    if (backup != null && r >= 54)
                        break;
                }

                if (backup != null)
                    view.Labels.Add(backup);
            }

            PlaceIDs(view, view.Nodes, view.Labels, view.Lines, width);
            return view;
        }

        static void PlaceIDs(
            RouteChartLayout view,
            IList<RouteChartNode> nodes,
            IList<RouteChartLabel> labels,
            IList<RouteChartLine> lines,
            double width)
        {
            var placed = new List<RouteChartNode>();
            for (var i = 0; i < nodes.Count; i++)
            {
                var node = nodes[i];
                var half = IDHalfWidth(node.ID);
                for (var a = 0; a < IDAngles.Length; a++)
                {
                    var angle = IDAngles[a];
                    var x = node.X + Math.Cos(angle * Math.PI / 8) * (node.Radius + half);
                    var y = node.Y + Math.Sin(angle * Math.PI / 8) * (node.Radius + 6);
                    if (x < half + 1 || x > width - half - 1 || y < 7 || y > width * 0.6 - 7)
                        continue;

                    var blocked = false;
                    for (var n = 0; n < nodes.Count; n++)
                    {
                        var other = nodes[n];
                        if (other == node)
                            continue;

                        var dx = Math.Max(0, Math.Abs(other.X - x) - half);
                        var dy = Math.Max(0, Math.Abs(other.Y - y) - 6);
                        if (Math.Sqrt(dx * dx + dy * dy) < other.Radius)
                        {
                            blocked = true;
                            break;
                        }
                    }
                    if (blocked)
                        continue;

                    for (var l = 0; l < labels.Count; l++)
                    {
                        var label = labels[l];
                        if (Math.Abs(label.X - x) < label.Width / 2 + half + 1 &&
                            Math.Abs(label.Y - y) < 16)
                        {
                            blocked = true;
                            break;
                        }
                    }
                    if (blocked)
                        continue;

                    for (var p = 0; p < placed.Count; p++)
                    {
                        var other = placed[p];
                        if (Math.Abs(other.IDX - x) < half + IDHalfWidth(other.ID) + 2 &&
                            Math.Abs(other.IDY - y) < 14)
                        {
                            blocked = true;
                            break;
                        }
                    }
                    if (blocked)
                        continue;

                    node.IDX = x;
                    node.IDY = y;

                    var lineBlocked = false;
                    for (var l = 0; l < lines.Count; l++)
                    {
                        var line = lines[l];
                        var dx = line.To.X - line.From.X;
                        var dy = line.To.Y - line.From.Y;
                        var lengthSquared = dx * dx + dy * dy;
                        var t = lengthSquared > 0
                            ? ((x - line.From.X) * dx + (y - line.From.Y) * dy) / lengthSquared
                            : 0;
                        var lx = x - line.From.X - t * dx;
                        var ly = y - line.From.Y - t * dy;
                        if (t > 0 && t < 1 && Math.Sqrt(lx * lx + ly * ly) < half + 2)
                        {
                            lineBlocked = true;
                            break;
                        }
                    }
                    if (!lineBlocked)
                        break;
                }
                placed.Add(node);
            }
        }

        static RouteChartNode FindNode(IList<RouteChartNode> nodes, string id)
        {
            for (var i = 0; i < nodes.Count; i++)
            {
                if (nodes[i].ID == id)
                    return nodes[i];
            }
            return null;
        }
    }
}
