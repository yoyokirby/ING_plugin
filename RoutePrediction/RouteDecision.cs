using System;
using System.Collections.Generic;
using System.Globalization;

namespace Sakuno.KanColle.Amatsukaze.Plugin.RoutePrediction
{
    internal sealed class RouteOption
    {
        internal string To;
        internal double? Probability;
    }

    internal sealed class RouteDecision
    {
        internal readonly List<RouteOption> Options = new List<RouteOption>();
        internal string Reason = string.Empty;
    }

    internal static class RouteDecisions
    {
        internal static RouteDecision Go(string to, string reason)
        {
            var decision = new RouteDecision { Reason = reason ?? string.Empty };
            decision.Options.Add(new RouteOption { To = to, Probability = 1 });
            return decision;
        }

        internal static RouteDecision Split(string a, double percent, string b, string reason)
        {
            var decision = new RouteDecision { Reason = reason ?? string.Empty };
            decision.Options.Add(new RouteOption { To = a, Probability = percent / 100.0 });
            decision.Options.Add(new RouteOption { To = b, Probability = (100.0 - percent) / 100.0 });
            return decision;
        }

        internal static RouteDecision Unknown(string reason, params string[] destinations)
        {
            var decision = new RouteDecision { Reason = reason ?? string.Empty };
            if (destinations != null)
            {
                for (var i = 0; i < destinations.Length; i++)
                {
                    decision.Options.Add(new RouteOption
                    {
                        To = destinations[i],
                        Probability = null,
                    });
                }
            }
            return decision;
        }

        internal static RouteDecision Three(string a, double first, string b, double second, string c, string reason)
        {
            var decision = new RouteDecision { Reason = reason ?? string.Empty };
            decision.Options.Add(new RouteOption { To = a, Probability = first / 100.0 });
            decision.Options.Add(new RouteOption { To = b, Probability = second / 100.0 });
            decision.Options.Add(new RouteOption { To = c, Probability = (100.0 - first - second) / 100.0 });
            return decision;
        }

        internal static RouteDecision Scout(double[] scores, int coefficient, double low, double high, string fail, string pass)
        {
            var score = coefficient > 0 && coefficient <= scores.Length ? scores[coefficient - 1] : 0;
            var label = "索敌 ×" + coefficient + " 为 " +
                        score.ToString("0.00", CultureInfo.InvariantCulture);
            if (score >= high)
                return Go(pass, label + "，达到 " + FormatNumber(high));
            if (score < low)
                return Go(fail, label + "，低于 " + FormatNumber(low));
            return Unknown(label + "，处于随机区间 " + FormatNumber(low) + "–" + FormatNumber(high), fail, pass);
        }

        internal static RouteDecision First(string to, double? percent, RouteDecision rest, string reason)
        {
            if (rest == null)
                return Go(to, reason);

            var p = percent.HasValue ? (double?)(percent.Value / 100.0) : null;
            var decision = new RouteDecision { Reason = (reason ?? string.Empty) + "，再判定" + rest.Reason };
            decision.Options.Add(new RouteOption { To = to, Probability = p });

            for (var i = 0; i < rest.Options.Count; i++)
            {
                var next = rest.Options[i];
                double? scaled = null;
                if (p.HasValue && next.Probability.HasValue)
                    scaled = (1.0 - p.Value) * next.Probability.Value;

                if (next.To != to)
                {
                    decision.Options.Add(new RouteOption { To = next.To, Probability = scaled });
                }
                else if (next.Probability.HasValue && Math.Abs(next.Probability.Value - 1.0) < 1e-12)
                {
                    decision.Options[0].Probability = 1;
                }
                else if (!p.HasValue || !scaled.HasValue)
                {
                    decision.Options[0].Probability = null;
                }
                else
                {
                    decision.Options[0].Probability = p.Value + scaled.Value;
                }
            }

            return decision;
        }

        static string FormatNumber(double value)
        {
            if (Math.Abs(value - Math.Round(value)) < 1e-12)
                return Math.Round(value).ToString(CultureInfo.InvariantCulture);
            return value.ToString("0.##", CultureInfo.InvariantCulture);
        }
    }
}
