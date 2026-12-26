using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Sakuno.KanColle.Amatsukaze.Plugin.ExpeditionCheck
{
    internal sealed class ExpeditionFleetSummary
    {
        internal int DeckID;
        internal int ShipCount;
        internal int FlagshipLv;
        internal int FlagshipShiptype;
        internal int LevelSum;
        internal int Firepower;
        internal int AA;
        internal int ASW;
        internal int LoS;
        internal int DrumCount;
        internal int DrumCarrierCount;
        internal int SparkledCount;
        internal bool AllSparkled;
        internal int HigherLevelThanFlagshipCount;
    }

    internal sealed class ExpeditionSchemeCheck
    {
        internal string Text;
        internal bool OK;
    }

    internal sealed class ExpeditionCheckItem
    {
        internal string Label;
        internal bool OK;
        internal List<ExpeditionSchemeCheck> Schemes = new List<ExpeditionSchemeCheck>();
    }

    internal sealed class ExpeditionBigSuccessResult
    {
        internal string Kind;
        internal double Rate;
        internal double RawRate;
        internal bool OK;
        internal string Note;
        internal List<ExpeditionCheckItem> Items = new List<ExpeditionCheckItem>();
    }

    internal sealed class ExpeditionCheckResult
    {
        internal int DeckID;
        internal bool OK;
        internal List<string> Missing = new List<string>();
        internal List<ExpeditionCheckItem> Items = new List<ExpeditionCheckItem>();
        internal ExpeditionFleetSummary Summary;
        internal ExpeditionBigSuccessResult BigSuccess;
    }

    internal static class ExpeditionCheckEvaluator
    {
        internal const int DrumMasterID = 75;
        internal const int SparkleCondition = 50;
        internal const int CveShiptype = 27;

        static readonly HashSet<int> KnownAreas = new HashSet<int> { 1, 2, 3, 4, 5, 7 };

        static readonly Dictionary<int, int> MoraleRequirements = new Dictionary<int, int>
        {
            { 1, 28 }, { 2, 13 }, { 3, 22 }, { 6, 1 },
        };

        static readonly Dictionary<int, int[]> OverdrumBigSuccess = new Dictionary<int, int[]>
        {
            { 21, new[] { 3, 4 } }, { 24, new[] { 0, 2 } }, { 37, new[] { 4, 5 } },
            { 38, new[] { 8, 10 } }, { 40, new[] { 0, 4 } }, { 44, new[] { 6, 8 } },
            { 142, new[] { 4, 6 } },
        };

        static readonly HashSet<int> FlagshipBigSuccess = new HashSet<int>
        {
            101, 102, 103, 104, 105, 112, 113, 114, 115,
            41, 43, 45, 46, 32, 131, 132, 133, 141,
        };

        static readonly string[] CveNameParts =
        {
            "大鷹", "神鷹", "雲鷹", "鳳鷹", "Gambier Bay", "Langley", "瑞鳳改二乙",
        };

        static readonly Dictionary<int, string> ShiptypeLabels = new Dictionary<int, string>
        {
            { 1, "海防" }, { 2, "驱逐" }, { 3, "轻巡" }, { 4, "雷巡" },
            { 5, "重巡" }, { 6, "航巡" }, { 7, "轻母" }, { 8, "高战" },
            { 9, "战舰" }, { 10, "航战" }, { 11, "正母" }, { 13, "潜水" },
            { 14, "潜母" }, { 16, "水母" }, { 18, "装母" }, { 20, "潜母艦" },
            { 21, "练巡" }, { 27, "护卫空母" },
        };

        static readonly int[] DE = { 1 };
        static readonly int[] DD = { 2 };
        static readonly int[] DD_OR_DE = { 1, 2 };
        static readonly int[] CL = { 3 };
        static readonly int[] CVL = { 7 };
        static readonly int[] CT = { 21 };
        static readonly int[] CVE = { 27 };
        static readonly List<List<ExpeditionShiptypeRule>> EscortSpecial2;
        static readonly Dictionary<int, List<List<ExpeditionShiptypeRule>>> KnownCompositionSchemes;

        static ExpeditionCheckEvaluator()
        {
            EscortSpecial2 = new List<List<ExpeditionShiptypeRule>>
            {
                Scheme(Rule(CL, 1), Rule(DD_OR_DE, 2)),
                Scheme(Rule(DD, 1), Rule(DE, 3)),
                Scheme(Rule(CL, 1), Rule(DE, 2)),
                Scheme(Rule(CT, 1), Rule(DE, 2)),
                Scheme(Rule(CVE, 1), Rule(DE, 2)),
                Scheme(Rule(CVE, 1), Rule(DD, 2)),
            };

            KnownCompositionSchemes = new Dictionary<int, List<List<ExpeditionShiptypeRule>>>
            {
                { 4, EscortSpecial2 },
                { 5, EscortSpecial2 },
                { 9, EscortSpecial2 },
                { 42, EscortSpecial2 },
                { 102, new List<List<ExpeditionShiptypeRule>>
                    {
                        Scheme(Rule(CL, 1), Rule(DD_OR_DE, 3)),
                        Scheme(Rule(CL, 1), Rule(DE, 2)),
                        Scheme(Rule(DD, 1), Rule(DE, 3)),
                        Scheme(Rule(CT, 1), Rule(DE, 2)),
                        Scheme(Rule(CVE, 1), Rule(DD, 2)),
                        Scheme(Rule(CVE, 1), Rule(DE, 2)),
                    } },
                { 103, new List<List<ExpeditionShiptypeRule>>
                    {
                        Scheme(Rule(CL, 1), Rule(DD, 2)),
                        Scheme(Rule(CL, 1), Rule(DE, 2)),
                        Scheme(Rule(DD, 1), Rule(DE, 3)),
                        Scheme(Rule(CT, 1), Rule(DE, 2)),
                        Scheme(Rule(CVE, 1), Rule(DD, 2)),
                        Scheme(Rule(CVE, 1), Rule(DE, 2)),
                    } },
                { 104, new List<List<ExpeditionShiptypeRule>>
                    {
                        Scheme(Rule(CL, 1), Rule(DD, 3)),
                        Scheme(Rule(CL, 1), Rule(DE, 2)),
                        Scheme(Rule(DD, 1), Rule(DE, 3)),
                        Scheme(Rule(CT, 1), Rule(DE, 2)),
                        Scheme(Rule(CVE, 1), Rule(DD, 2)),
                        Scheme(Rule(CVE, 1), Rule(DE, 2)),
                    } },
                { 105, new List<List<ExpeditionShiptypeRule>>
                    {
                        Scheme(Rule(CL, 1), Rule(DD, 3)),
                        Scheme(Rule(CL, 1), Rule(DE, 2)),
                        Scheme(Rule(DD, 1), Rule(DE, 3)),
                        Scheme(Rule(CT, 1), Rule(DE, 2)),
                        Scheme(Rule(CVE, 1), Rule(DD, 2)),
                        Scheme(Rule(CVE, 1), Rule(DE, 2)),
                    } },
                { 43, new List<List<ExpeditionShiptypeRule>>
                    {
                        Scheme(Rule(CVE, 1), Rule(DD, 2)),
                        Scheme(Rule(CVE, 1), Rule(DE, 2)),
                        Scheme(Rule(CVL, 1), Rule(CL, 1), Rule(DD, 4)),
                        Scheme(Rule(CVL, 1), Rule(CL, 1), Rule(DE, 2)),
                        Scheme(Rule(CVL, 1), Rule(DD, 1), Rule(DE, 3)),
                        Scheme(Rule(CVL, 1), Rule(CT, 1), Rule(DE, 2)),
                        Scheme(Rule(CVL, 1), Rule(CVE, 1), Rule(DD, 2)),
                        Scheme(Rule(CVL, 1), Rule(CVE, 1), Rule(DE, 2)),
                    } },
                { 45, new List<List<ExpeditionShiptypeRule>>
                    {
                        Scheme(Rule(CVE, 1), Rule(DD_OR_DE, 4)),
                        Scheme(Rule(CVL, 1), Rule(DD_OR_DE, 4)),
                    } },
            };
        }

        static ExpeditionShiptypeRule Rule(int[] types, int count)
        {
            return new ExpeditionShiptypeRule { Shiptype = types, Count = count };
        }

        static List<ExpeditionShiptypeRule> Scheme(params ExpeditionShiptypeRule[] rules)
        {
            return new List<ExpeditionShiptypeRule>(rules);
        }

        internal static bool IsKnownExpeditionArea(int area)
        {
            return KnownAreas.Contains(area);
        }

        internal static string ShiptypeLabel(int typeId)
        {
            string label;
            return ShiptypeLabels.TryGetValue(typeId, out label)
                ? label
                : "舰种" + typeId.ToString(CultureInfo.InvariantCulture);
        }

        internal static string FormatShiptypeRules(IList<ExpeditionShiptypeRule> rules)
        {
            var parts = new List<string>();
            for (var i = 0; i < rules.Count; i++)
            {
                var rule = rules[i];
                var types = new List<string>();
                for (var j = 0; j < rule.Shiptype.Length; j++)
                    types.Add(ShiptypeLabel(rule.Shiptype[j]));
                parts.Add(string.Join("/", types.ToArray()) + rule.Count.ToString(CultureInfo.InvariantCulture));
            }
            return string.Join(" ", parts.ToArray());
        }

        internal static string FormatBigSuccessRate(double rate)
        {
            if (rate >= 99.95)
                return "100%";
            if (rate <= 0)
                return "0%";
            return rate.ToString("0.0", CultureInfo.InvariantCulture) + "%";
        }

        internal static ExpeditionCheckResult Evaluate(
            ExpeditionRequirement req,
            int deckId,
            ExpeditionState state)
        {
            var fleet = state != null ? state.GetFleet(deckId) : null;
            var ships = fleet != null ? fleet.Ships : new List<ExpeditionShipState>();
            var summary = Summarize(deckId, state);
            var missing = new List<string>();
            var items = new List<ExpeditionCheckItem>();

            if (fleet == null || ships.Count == 0)
            {
                missing.Add("无舰队");
                items.Add(CheckItem("舰队编入舰娘", false));
            }

            CheckMinRequirement(missing, items, "旗Lv", "旗舰等级", summary.FlagshipLv, req.FlagshipLv);
            CheckMinRequirement(missing, items, "舰数", "舰娘数", summary.ShipCount, req.ShipCount);
            CheckMinRequirement(missing, items, "总Lv", "舰队总等级", summary.LevelSum, req.FleetLv);

            if (req.FlagshipShiptype > 0)
            {
                var flagshipOk = ships.Count > 0 && ShipMatchesType(ships[0], req.FlagshipShiptype);
                if (!flagshipOk)
                    missing.Add("旗舰" + ShiptypeLabel(req.FlagshipShiptype));
                items.Add(CheckItem("旗舰为" + ShiptypeLabel(req.FlagshipShiptype), flagshipOk));
            }

            var schemes = CompositionSchemes(req).Where(scheme => scheme.Count > 0).ToList();
            if (schemes.Count > 0)
            {
                var schemeChecks = new List<ExpeditionSchemeCheck>();
                for (var i = 0; i < schemes.Count; i++)
                {
                    schemeChecks.Add(new ExpeditionSchemeCheck
                    {
                        Text = FormatShiptypeRules(schemes[i]),
                        OK = SchemeMatches(schemes[i], ships),
                    });
                }
                var compositionOk = schemeChecks.Any(check => check.OK);
                if (!compositionOk)
                {
                    var shortRules = req.RequiredShiptypes.Count > 0 ? req.RequiredShiptypes : schemes[0];
                    missing.Add("编成" + FormatShiptypeRules(shortRules));
                }
                items.Add(new ExpeditionCheckItem
                {
                    Label = "舰队构成",
                    OK = compositionOk,
                    Schemes = schemeChecks,
                });
            }

            CheckMinRequirement(missing, items, "鼓舰", "携带鼓桶的舰娘数",
                summary.DrumCarrierCount, req.DrumShipCount);
            CheckMinRequirement(missing, items, "鼓桶", "鼓桶总数", summary.DrumCount, req.DrumCount);

            var extra = req.RequiredExtra ?? new ExpeditionExtraRequirement();
            CheckMinRequirement(missing, items, "火力", "舰队火力", summary.Firepower, extra.Firepower);
            CheckMinRequirement(missing, items, "对空", "舰队对空", summary.AA, extra.AA);
            CheckMinRequirement(missing, items, "对潜", "舰队对潜", summary.ASW, extra.ASW);
            CheckMinRequirement(missing, items, "索敌", "舰队索敌", summary.LoS, extra.LoS);

            int moraleReq;
            if (MoraleRequirements.TryGetValue(req.ID, out moraleReq) && moraleReq > 0)
            {
                var lowMorale = ships.Count(ship => ship.Condition < moraleReq);
                if (lowMorale > 0)
                    missing.Add("士气" + moraleReq.ToString(CultureInfo.InvariantCulture) + "+");
                items.Add(CheckItem(
                    lowMorale > 0
                        ? "全员士气至少为" + moraleReq.ToString(CultureInfo.InvariantCulture) +
                          "（" + lowMorale.ToString(CultureInfo.InvariantCulture) + "舰不足）"
                        : "全员士气至少为" + moraleReq.ToString(CultureInfo.InvariantCulture),
                    lowMorale == 0));
            }

            var needSupply = ships.Count(ship => ship.NeedsResupply);
            if (needSupply > 0)
                missing.Add("补给" + needSupply.ToString(CultureInfo.InvariantCulture));
            items.Add(CheckItem(
                needSupply > 0
                    ? "舰队补给（" + needSupply.ToString(CultureInfo.InvariantCulture) + "舰未补给）"
                    : "舰队补给",
                needSupply == 0));

            return new ExpeditionCheckResult
            {
                DeckID = deckId,
                OK = missing.Count == 0,
                Missing = missing,
                Items = items,
                Summary = summary,
                BigSuccess = EvaluateBigSuccess(req, summary),
            };
        }

        internal static ExpeditionFleetSummary Summarize(int deckId, ExpeditionState state)
        {
            var fleet = state != null ? state.GetFleet(deckId) : null;
            var ships = fleet != null ? fleet.Ships : new List<ExpeditionShipState>();
            var summary = new ExpeditionFleetSummary { DeckID = deckId };
            var flagshipLv = ships.Count > 0 ? ships[0].Level : 0;
            summary.FlagshipLv = flagshipLv;
            summary.ShipCount = ships.Count;
            summary.FlagshipShiptype = ships.Count > 0 ? ShiptypeOf(ships[0]) : 0;

            for (var i = 0; i < ships.Count; i++)
            {
                var ship = ships[i];
                summary.Firepower += Math.Max(0, ship.Firepower);
                summary.AA += Math.Max(0, ship.AA);
                summary.ASW += Math.Max(0, ship.ASW);
                summary.LoS += Math.Max(0, ship.LoS);
                summary.LevelSum += Math.Max(0, ship.Level);
                summary.DrumCount += ship.Drums;
                if (ship.Drums > 0)
                    summary.DrumCarrierCount++;
                if (ship.Condition >= SparkleCondition)
                    summary.SparkledCount++;
                if (ship.Level > flagshipLv)
                    summary.HigherLevelThanFlagshipCount++;
            }

            summary.AllSparkled = ships.Count > 0 && summary.SparkledCount == ships.Count;
            return summary;
        }

        static ExpeditionBigSuccessResult EvaluateBigSuccess(
            ExpeditionRequirement req,
            ExpeditionFleetSummary summary)
        {
            var sparkleItem = CheckItem(
                "全员闪烁（士气≥" + SparkleCondition.ToString(CultureInfo.InvariantCulture) + "）：" +
                summary.SparkledCount.ToString(CultureInfo.InvariantCulture) + "/" +
                summary.ShipCount.ToString(CultureInfo.InvariantCulture),
                summary.AllSparkled);

            int[] overdrumRange;
            if (OverdrumBigSuccess.TryGetValue(req.ID, out overdrumRange))
            {
                var min = overdrumRange[0];
                var max = overdrumRange[1];
                var score = 0;
                if (summary.DrumCount >= max)
                    score = summary.SparkledCount * 15 + 40;
                else if (min == 0)
                    score = summary.SparkledCount * 15 + 20;
                else if (summary.DrumCount >= min)
                    score = summary.SparkledCount * 15 + 5;

                var rawRate = NormalizedRate(score);
                return new ExpeditionBigSuccessResult
                {
                    Kind = "drum",
                    Rate = CapRate(rawRate),
                    RawRate = rawRate,
                    OK = rawRate >= 100,
                    Note = "鼓" + summary.DrumCount.ToString(CultureInfo.InvariantCulture) + "/" +
                        max.ToString(CultureInfo.InvariantCulture),
                    Items = new List<ExpeditionCheckItem>
                    {
                        CheckItem("鼓桶携带数达到" + max.ToString(CultureInfo.InvariantCulture) +
                            "（当前" + summary.DrumCount.ToString(CultureInfo.InvariantCulture) + "）",
                            summary.DrumCount >= max),
                        sparkleItem,
                    },
                };
            }

            if (FlagshipBigSuccess.Contains(req.ID))
            {
                var score = summary.SparkledCount * 15 + 15 +
                    (int)Math.Floor(Math.Sqrt(summary.FlagshipLv) + summary.FlagshipLv / 10.0);
                var rawRate = NormalizedRate(score);
                var higherOk = summary.HigherLevelThanFlagshipCount == 0;
                return new ExpeditionBigSuccessResult
                {
                    Kind = "flagship",
                    Rate = CapRate(rawRate),
                    RawRate = rawRate,
                    OK = rawRate >= 100 && higherOk,
                    Note = higherOk ? "旗舰型" : "有高Lv僚舰",
                    Items = new List<ExpeditionCheckItem>
                    {
                        sparkleItem,
                        CheckItem("无等级高于旗舰的僚舰", higherOk),
                    },
                };
            }

            var guaranteed = summary.ShipCount > 0 && summary.AllSparkled;
            return new ExpeditionBigSuccessResult
            {
                Kind = "normal",
                Rate = guaranteed ? 100 : 0,
                RawRate = guaranteed ? 100 : 0,
                OK = guaranteed,
                Note = guaranteed ? "全闪" : "需全闪",
                Items = new List<ExpeditionCheckItem> { sparkleItem },
            };
        }

        internal static List<List<ExpeditionShiptypeRule>> CompositionSchemes(ExpeditionRequirement req)
        {
            List<List<ExpeditionShiptypeRule>> known;
            if (KnownCompositionSchemes.TryGetValue(req.ID, out known))
                return known;
            if (req.RequiredShiptypeSchemes != null && req.RequiredShiptypeSchemes.Count > 0)
                return req.RequiredShiptypeSchemes;
            return new List<List<ExpeditionShiptypeRule>> { req.RequiredShiptypes };
        }

        internal static bool SchemeMatches(
            IList<ExpeditionShiptypeRule> scheme,
            IList<ExpeditionShipState> ships)
        {
            if (scheme == null || scheme.Count == 0)
                return true;

            var groups = new List<GroupInfo>();
            for (var i = 0; i < scheme.Count; i++)
            {
                var candidates = new List<int>();
                for (var shipIndex = 0; shipIndex < ships.Count; shipIndex++)
                {
                    for (var typeIndex = 0; typeIndex < scheme[i].Shiptype.Length; typeIndex++)
                    {
                        if (ShipMatchesType(ships[shipIndex], scheme[i].Shiptype[typeIndex]))
                        {
                            candidates.Add(shipIndex);
                            break;
                        }
                    }
                }
                groups.Add(new GroupInfo { Rule = scheme[i], Candidates = candidates });
            }

            groups.Sort(delegate(GroupInfo left, GroupInfo right)
            {
                return left.Candidates.Count.CompareTo(right.Candidates.Count);
            });

            for (var i = 0; i < groups.Count; i++)
            {
                if (groups[i].Candidates.Count < groups[i].Rule.Count)
                    return false;
            }

            return Assign(groups, 0, new HashSet<int>());
        }

        static bool Assign(IList<GroupInfo> groups, int index, HashSet<int> used)
        {
            if (index >= groups.Count)
                return true;

            var info = groups[index];
            return ChooseCandidates(
                info.Candidates,
                info.Rule.Count,
                0,
                used,
                new HashSet<int>(),
                delegate(HashSet<int> nextUsed)
                {
                    return Assign(groups, index + 1, nextUsed);
                });
        }

        static bool ChooseCandidates(
            IList<int> candidates,
            int needed,
            int start,
            HashSet<int> used,
            HashSet<int> picked,
            Func<HashSet<int>, bool> onChosen)
        {
            if (picked.Count >= needed)
            {
                var next = new HashSet<int>(used);
                foreach (var value in picked)
                    next.Add(value);
                return onChosen(next);
            }

            for (var i = start; i < candidates.Count; i++)
            {
                var candidate = candidates[i];
                if (used.Contains(candidate) || picked.Contains(candidate))
                    continue;

                picked.Add(candidate);
                if (ChooseCandidates(candidates, needed, i + 1, used, picked, onChosen))
                    return true;
                picked.Remove(candidate);
            }

            return false;
        }

        static bool ShipMatchesType(ExpeditionShipState ship, int typeId)
        {
            if (typeId == CveShiptype)
                return IsCveShip(ship);
            return ship.Type == typeId;
        }

        internal static bool IsCveShip(ExpeditionShipState ship)
        {
            if (ship == null || ship.Type != 7 || string.IsNullOrEmpty(ship.Name))
                return false;

            for (var i = 0; i < CveNameParts.Length; i++)
            {
                if (ship.Name.IndexOf(CveNameParts[i], StringComparison.Ordinal) >= 0)
                    return true;
            }
            return false;
        }

        static int ShiptypeOf(ExpeditionShipState ship)
        {
            return IsCveShip(ship) ? CveShiptype : ship.Type;
        }

        static void CheckMinRequirement(
            List<string> missing,
            List<ExpeditionCheckItem> items,
            string shortLabel,
            string verboseLabel,
            int actual,
            int required)
        {
            if (required <= 0)
                return;

            var ok = actual >= required;
            if (!ok)
            {
                missing.Add(shortLabel + actual.ToString(CultureInfo.InvariantCulture) + "/" +
                    required.ToString(CultureInfo.InvariantCulture));
            }
            items.Add(CheckItem(
                verboseLabel + "至少为" + required.ToString(CultureInfo.InvariantCulture) +
                "（当前" + actual.ToString(CultureInfo.InvariantCulture) + "）",
                ok));
        }

        static ExpeditionCheckItem CheckItem(string label, bool ok)
        {
            return new ExpeditionCheckItem { Label = label, OK = ok };
        }

        static double NormalizedRate(double score)
        {
            return Math.Floor(score / 0.0099 + 0.5) / 100.0;
        }

        static double CapRate(double rawRate)
        {
            if (double.IsNaN(rawRate) || double.IsInfinity(rawRate) || rawRate < 0)
                return 0;
            return Math.Min(100, rawRate);
        }

        sealed class GroupInfo
        {
            internal ExpeditionShiptypeRule Rule;
            internal List<int> Candidates;
        }
    }
}
