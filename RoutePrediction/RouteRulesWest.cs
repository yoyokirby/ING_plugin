using System.Collections.Generic;

namespace Sakuno.KanColle.Amatsukaze.Plugin.RoutePrediction
{
    internal static class RouteRulesWest
    {
        static readonly double[] Split4_2 = { 9.96, 17.2, 57.72, 71.69, 86.06, 91.44, 91.14 };

        internal static RouteDecision Decide(string key, RouteFleet f, List<string> path)
        {
            var d = f.Escorts;
            var big = f.Capital;
            switch (key)
            {
                case "4-1/1":
                case "4-5/1":
                    return RouteDecisions.Split("A", 50, "C", "起点等概率分岔");
                case "4-1/C":
                    if (big >= 5) return RouteDecisions.Go("E", "大型舰至少 5 艘");
                    if (big <= 2) return RouteDecisions.Go("F", "大型舰不超过 2 艘");
                    return RouteDecisions.Split("E", big == 4 ? 70 : 50, "F", "大型舰 " + big + " 艘");
                case "4-1/D":
                    if (big >= 5) return RouteDecisions.Go("H", "大型舰至少 5 艘");
                    if (f.SS != 0) return RouteDecisions.Split("G", 30, "H", "含潜水系");
                    if (big == 4) return RouteDecisions.Go("G", "大型舰 4 艘");
                    if (big == 0)
                        return RouteDecisions.Go(d >= 2 ? "H" : "G", "无大型舰，护卫 " + d + " 艘");
                    if (d >= 4) return RouteDecisions.Go("H", "至少 4 艘护卫");
                    if (d != 2 || f.CL == 0)
                        return RouteDecisions.Go("G", "未满足双护卫与轻巡条件");
                    if (f.Heavy != 0 && f.Heavy + f.CL + f.CT == 3)
                        return RouteDecisions.Go("H", "双护卫与 3 艘巡洋舰");
                    return RouteDecisions.Split("G", 50, "H", "双护卫与轻巡");
                case "4-1/F":
                    return RouteDecisions.Go(
                        big == 0 && (d == 6 || (f.CL != 0 && d >= 4)) ? "H" : "D",
                        "按大型舰、轻巡与护卫判断");
                case "4-1/H":
                    if (f.SS != 0 || big >= 5)
                        return RouteDecisions.Go("I", "含潜水系或大型舰至少 5 艘");
                    if (d >= 2 && big <= 1)
                        return RouteDecisions.Go("J", "双护卫且大型舰不超过 1 艘");
                    return RouteDecisions.Unknown("其余编成，比例未明", "I", "J");

                case "4-2/1":
                    return RouteDecisions.Split(
                        "A",
                        d >= 0 && d < Split4_2.Length ? Split4_2[d] : 9.96,
                        "B",
                        "驱逐与海防共 " + d + " 艘");
                case "4-2/A":
                    if (d <= 1) return RouteDecisions.Go("E", "护卫不足 2 艘");
                    if (f.SS != 0) return RouteDecisions.Unknown("含潜水系", "C", "E");
                    if (d >= 4 || (f.CL != 0 && d >= 3))
                        return RouteDecisions.Go("C", "满足护卫条件");
                    return RouteDecisions.Split("C", f.CL != 0 ? 85 : 60, "E",
                        f.CL != 0 ? "含轻巡" : "无轻巡");
                case "4-2/C":
                    if (d <= 1 || big >= 4)
                        return RouteDecisions.Go("G", "护卫不足或大型舰至少 4 艘");
                    if (big == 3)
                        return RouteDecisions.Split("G", f.CL != 0 ? 65 : 85, "L", "大型舰 3 艘");
                    return f.CL != 0 || d >= 4
                        ? RouteDecisions.Go("L", "含轻巡或护卫至少 4 艘")
                        : RouteDecisions.Split("G", 65, "L", "其余编成");
                case "4-2/D":
                    if (f.CL + d >= 4 || (big <= 2 && d >= 2))
                        return RouteDecisions.Go("C", "满足轻型护卫条件");
                    if (big == 6) return RouteDecisions.Go("H", "全大型舰");
                    return RouteDecisions.Split("C",
                        big <= 2 ? 40 : d >= 2 ? 50 : 15, "H", "按大型舰和护卫数量判定");
                case "4-2/G":
                    if (d >= 3 || (d == 2 && (f.CL + f.CAV + f.AV != 0 || f.Battleships == 4)))
                        return RouteDecisions.Go("L", "满足护卫条件");
                    if (d == 2) return RouteDecisions.Split("L", 65, "F", "双护卫");
                    if (big >= 5) return RouteDecisions.Unknown("大型舰至少 5 艘，倾向 I", "L", "I");
                    return RouteDecisions.First("L", big >= 3 ? (double?)null : big == 2 ? (double?)60 : null,
                        f.SS != 0
                            ? RouteDecisions.Split("F", 80, "I", "潜艇")
                            : RouteDecisions.Go("F", "余量"),
                        "护卫不足，按大型舰数判定");
                case "4-2/H":
                    if (f.DD >= 2) return RouteDecisions.Go("G", "驱逐至少 2 艘");
                    return RouteDecisions.Split("G", d >= 2 ? 80 : big >= 5 ? 20 : 50, "K",
                        "按护卫与大型舰数量判定");

                case "4-3/1":
                    if (f.CV != 0) return RouteDecisions.Go("C", "含正规空母系");
                    if ((d >= 4 && (f.Fast || big == 0)) || (d >= 3 && f.CL != 0))
                        return RouteDecisions.Go("D", "满足护卫带路条件");
                    if ((d == 2 && f.CL != 0) || (d >= 2 && f.AO != 0))
                        return RouteDecisions.Go("A", "护卫搭配轻巡或补给舰");
                    return RouteDecisions.Split("A", 35, "C", "其余编成");
                case "4-3/A":
                    if (f.AV + f.AO + f.BBV != 0)
                        return RouteDecisions.Go("B", "含水母、补给舰或航战");
                    if (d >= 2 && f.CA >= 2) return RouteDecisions.Go("D", "双护卫与双重巡");
                    return f.CVL != 0
                        ? RouteDecisions.Go("B", "含轻母")
                        : RouteDecisions.Unknown("其余编成", "B", "D");
                case "4-3/B":
                    if (big >= 3 || d <= 1) return RouteDecisions.Go("E", "大型舰过多或护卫不足");
                    return f.Fast
                        ? RouteDecisions.Go("G", "全队高速以上")
                        : RouteDecisions.Split("E", 65, "G", "含低速舰");
                case "4-3/C":
                    if (big >= 4 || f.SS == f.Size)
                        return RouteDecisions.Go("F", "大型舰至少 4 艘或全潜艇");
                    if (d >= 2 && f.CL == 1 && f.SS == 0)
                        return RouteDecisions.Go("D", "轻巡 1 艘、双护卫且无潜艇");
                    return RouteDecisions.Split("D", d <= 1 ? 5 : f.CL >= 2 ? 35 : 17.5, "F",
                        "按护卫和轻巡数量判定");
                case "4-3/F":
                    if (f.SS != 0 || f.DD == 0 || f.Carriers == 0)
                        return RouteDecisions.Go("K", "含潜艇、无驱逐或无空母系");
                    return RouteDecisions.Split("H",
                        (big >= 3 ? 50 : 100) * (d <= 1 ? 0.35 : 1) * (f.Fast ? 1 : 0.35),
                        "K", "按大型舰、护卫与航速依次判定");
                case "4-3/G":
                    return f.CVL != 0
                        ? RouteDecisions.Split("H", 65, "I", "含轻母")
                        : RouteDecisions.Go("J", "无轻母");
                case "4-3/H":
                    return RouteDecisions.Split("I",
                        (f.Carriers == 2 ? 30 : 100) * (d >= 2 ? 0.3 : 1),
                        "N", "双空母和双护卫分别判定");
                case "4-3/K":
                    if (d <= 1 || f.Carriers >= 3 || f.Carriers == 0 || f.SS != 0)
                        return RouteDecisions.Go("L", "不满足护卫与空母带路条件");
                    return RouteDecisions.Split("L", 60, "N", "其余编成");
                case "4-3/L":
                    if ((f.CL == 0 && d == 0) || big >= 5 || f.Carriers == 0)
                        return RouteDecisions.Go("M", "轻型护卫或空母条件不满足");
                    if (f.SS != 0) return RouteDecisions.Unknown("含潜艇", "M", "N");
                    if (f.CA >= 2 || big <= 2)
                        return RouteDecisions.Go("N", "双重巡或大型舰不超过 2 艘");
                    return RouteDecisions.Split("M", big == 3 ? 35 : 50, "N", "大型舰 " + big + " 艘");

                case "4-4/1":
                    return d >= 2
                        ? RouteDecisions.Go("A", "驱逐与海防至少 2 艘")
                        : RouteDecisions.Split("A", 50, "B", "护卫不足 2 艘");
                case "4-4/B":
                    return big >= 4
                        ? RouteDecisions.Go("A", "大型舰至少 4 艘")
                        : RouteDecisions.Unknown("倾向 D，比例未明", "D", "F");
                case "4-4/E":
                    if (f.Battleships + f.CV >= 4)
                        return RouteDecisions.Go("G", "战舰系与正规空母系至少 4 艘");
                    if (d >= 2)
                    {
                        if (f.CL + f.Heavy != 0)
                            return RouteDecisions.Go("I", "双护卫搭配轻巡或重巡系");
                        if (f.DE >= 3 || (f.DE == 2 && f.AO + f.AS != 0))
                            return RouteDecisions.Go("C", "海防舰带路");
                        return RouteDecisions.Split("G", big >= 4 ? 80 : 35, "I", "按大型舰数量判定");
                    }
                    return f.SS >= 5
                        ? RouteDecisions.Go("G", "潜艇至少 5 艘")
                        : RouteDecisions.Unknown("护卫不足 2 艘", "I", "G");
                case "4-4/F":
                    return RouteDecisions.Go(big >= 3 ? "H" : "I", "按大型舰数量推测，待验证");
                case "4-4/G":
                    return RouteDecisions.Three("C", 25, "I", 50, "J", "随机分歧");
                case "4-4/I":
                    if (d >= 2 && (f.CV == 2 || f.Heavy == 2 || (f.CV == 0 && f.CL != 0)))
                        return RouteDecisions.Go("K", "满足双护卫带路条件");
                    return RouteDecisions.Split("H", d >= 2 ? 25 : 50, "K", "按护卫数量判定");

                case "4-5/E":
                    return RouteDecisions.Go(
                        f.Plus || f.AO != 0 || big >= 3 || (f.CL != 0 && d >= 2) ? "M" : "K",
                        "按航速与舰队组成判断");
                case "4-5/G":
                    if (f.Plus) return RouteDecisions.Go("H", "高速+ 以上");
                    if (big >= 4) return RouteDecisions.Go("D", "大型舰至少 4 艘");
                    return d >= 2
                        ? RouteDecisions.Go("H", "护卫至少 2 艘")
                        : RouteDecisions.Unknown("其余编成", "D", "H");
                case "4-5/H":
                    if (f.Plus && big <= 4) return RouteDecisions.Go("T", "高速+ 以上且大型舰不超过 4 艘");
                    if (f.CL != 0 && d >= 3) return RouteDecisions.Go("T", "轻巡与至少 3 艘护卫");
                    if (f.CL != 0 && d == 2)
                    {
                        return path.Contains("F")
                            ? RouteDecisions.Go("T", "双护卫且经过 F，去 T")
                            : RouteDecisions.Go("K", "双护卫未经过 F，去 K");
                    }
                    return RouteDecisions.Go("K", "不满足直达条件");
                case "4-5/K":
                    {
                        if (f.Battleships + f.CV >= 4 || big >= 5)
                            return RouteDecisions.Go("M", "大型舰过多");
                        if (path.Contains("E") && d <= 1)
                            return RouteDecisions.Go("M", "经过 E 且护卫不足");
                        var check = RouteDecisions.Scout(f.Scores, 2, 60, 70, "L", "T");
                        return path.Contains("E") || f.SS != 0
                            ? RouteDecisions.First("M", null, check, "经过 E 或含潜水系")
                            : check;
                    }
                case "4-5/M":
                    if (f.Fastest) return RouteDecisions.Go("N", "全队最速");
                    if (f.DD <= 1 || !f.Fast) return RouteDecisions.Go("R", "驱逐不足或含低速舰");
                    return RouteDecisions.Go(f.Plus || f.Battleships + f.CV <= 1 ? "N" : "R",
                        "按航速和大型舰数量判定");
                case "4-5/O":
                    return !f.Fast && f.CAV <= 1
                        ? RouteDecisions.Go("N", "低速且航巡不超过 1 艘")
                        : RouteDecisions.Unknown("重型编成倾向 N", "N", "T");
                case "4-5/Q":
                    return RouteDecisions.Scout(f.Scores, 2, 50, 60, "P",
                        big >= 5 || f.DD == 0 ? "O" : "N");
                case "4-5/R":
                    return RouteDecisions.Go(
                        f.Plus || (f.Fast && f.DD >= 2 && f.CAV + f.CL + f.AV != 0) ? "N" : "S",
                        "按航速、驱逐与辅助舰判断");
            }

            return null;
        }
    }
}
