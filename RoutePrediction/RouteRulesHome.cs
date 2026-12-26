using System;

namespace Sakuno.KanColle.Amatsukaze.Plugin.RoutePrediction
{
    internal static class RouteRulesHome
    {
        internal static RouteDecision Decide(string key, RouteFleet f)
        {
            var d = f.Escorts;
            switch (key)
            {
                case "1-1/A":
                    return RouteDecisions.Split("B", 15 + f.Size * 5, "C", "舰队共 " + f.Size + " 艘");

                case "1-2/1":
                    if (f.Size <= 5 && d == 4) return RouteDecisions.Go("A", "不超过 5 艘，驱逐与海防共 4 艘");
                    return RouteDecisions.Split("A", 70 - 10 * Math.Max(0, f.Size - 3), "B", "舰队共 " + f.Size + " 艘");
                case "1-2/A":
                    if (f.Fast) return RouteDecisions.Go("E", "全队高速以上");
                    if (d <= 3) return RouteDecisions.Go("D", "含低速舰，驱逐与海防不足 4 艘");
                    if (d == 6 || (f.CL + f.CT == 1 && d == 5) || (f.CL == 1 && f.DD == 4))
                        return RouteDecisions.Go("E", "符合驱逐护卫编成");
                    return RouteDecisions.Split("E", 65, "D", "其余低速编成");

                case "1-3/1":
                    if (f.AO != 0 || f.AV != 0) return RouteDecisions.Go("A", "含补给舰或水母");
                    if (f.Carriers != 0) return RouteDecisions.Go("C", "含空母系");
                    return RouteDecisions.Split("A", 50, "C", "随机出发");
                case "1-3/A":
                    if (f.AO != 0 || f.DE >= 4) return RouteDecisions.Go("D", "补给舰或 4 艘以上海防");
                    if (f.AV != 0 || d >= 4) return RouteDecisions.Split("D", 80, "E", "水母或驱逐与海防至少 4 艘");
                    if (f.SS != 0) return RouteDecisions.Go("E", "含潜水系");
                    return RouteDecisions.Split("D", 50, "E", "其余编成");
                case "1-3/F":
                    if (f.CV != 0 || f.BB != 0) return RouteDecisions.Go("H", "含正规空母系或战舰");
                    if (f.DD >= 4 || (f.CAV != 0 && f.DD >= 2) || (f.CL + f.CT != 0 && d >= 4))
                        return RouteDecisions.Go("J", "满足驱逐带路条件");
                    if (f.Light != 0 && f.DD >= 2 && f.Light + f.DD == f.Size)
                        return RouteDecisions.Split("H", 25, "J", "仅轻巡系与驱逐");
                    if ((f.CL == 0 && d >= 4) || f.SS != 0)
                        return RouteDecisions.Split("H", 75, "J", "无轻巡的护卫队或含潜水系");
                    return RouteDecisions.Split("H", 50, "J", "其余编成");
                case "1-3/H":
                    if (f.AO != 0) return RouteDecisions.Go("G", "含补给舰");
                    if (f.AV != 0 || f.CAV != 0) return RouteDecisions.Go("J", "含水母或航巡");
                    if (f.CL + f.CT != 0)
                        return f.DD >= 2
                            ? RouteDecisions.Go("J", "轻巡或练巡搭配至少 2 驱逐")
                            : RouteDecisions.Split("I", 65, "J", "驱逐不足 2 艘");
                    if (f.DD <= 1)
                        return RouteDecisions.Split("I", 75, "J", "无轻巡或练巡，驱逐不足 2 艘");
                    return RouteDecisions.Three("G", 40, "I", 18, "J", "无轻巡或练巡，驱逐至少 2 艘");

                case "1-4/1":
                    return RouteDecisions.Split("A", 50, "B", "随机出发");
                case "1-4/B":
                    if (f.Carriers >= 3 || f.Battleships >= 3 || d == 0)
                        return RouteDecisions.Go("D", "空母系或战舰系至少 3 艘，或无护卫");
                    if (d >= 3) return RouteDecisions.Go("C", "驱逐与海防至少 3 艘");
                    return RouteDecisions.Split("C", f.CL != 0 ? 80 : 60, "D", f.CL != 0 ? "含轻巡" : "无轻巡");
                case "1-4/D":
                    if (f.AS != 0) return RouteDecisions.Go("E", "含潜水母舰");
                    if (f.AV != 0) return RouteDecisions.Go("G", "含水母");
                    return RouteDecisions.Split("E", 50, "G", "其余编成");
                case "1-4/F":
                    if (d <= 1) return RouteDecisions.Split("H", 50, "I", "驱逐与海防不足 2 艘");
                    if (d >= 4 || f.AV != 0 || f.AO != 0 || f.AS != 0 || f.BBV >= 2)
                        return RouteDecisions.Go("E", "满足护卫或辅助舰带路");
                    return RouteDecisions.Split("E", d == 3 ? 80 : 60, "H", "驱逐与海防共 " + d + " 艘");
                case "1-4/J":
                    if ((f.CL != 0 && f.AV != 0 && d >= 2) || f.DD >= 4)
                        return RouteDecisions.Go("L", "满足轻巡水母护卫或 4 驱逐条件");
                    return RouteDecisions.Split("L", f.DD >= 2 ? 75 : 65, "K", "驱逐 " + f.DD + " 艘");

                case "1-5/C":
                    if (f.DE == f.Size) return RouteDecisions.Go("J", "全海防舰");
                    if (f.Size == 1 || f.Size >= 5) return RouteDecisions.Go("B", "单舰或至少 5 艘");
                    return RouteDecisions.Unknown("2 至 4 艘混编，比例未明", "B", "J");
                case "1-5/D":
                    if (f.Size == 1) return RouteDecisions.Go("E", "单舰");
                    if (f.SS != 0) return RouteDecisions.Go("F", "含潜水系");
                    if (f.Size >= 5) return RouteDecisions.Split("E", 65, "F", "至少 5 艘");
                    return f.AO != 0 || f.DE == f.Size
                        ? RouteDecisions.Go("E", "含补给舰或全海防舰")
                        : RouteDecisions.Go("F", "2 至 4 艘混编");
                case "1-5/E":
                    return RouteDecisions.Go(f.Size <= 4 && f.DE == f.Size ? "J" : "C", "按舰数及是否全海防舰判断");
                case "1-5/F":
                    if (f.BB + f.FBB + f.CV + f.SS != 0 || f.CVL >= 2 || f.CL >= 3)
                        return RouteDecisions.Go("I", "超过反潜编成限制");
                    return RouteDecisions.Go("G", "符合反潜编成");
                case "1-5/G":
                    return RouteDecisions.Go(f.Size <= 4 ? "J" : "H", "舰队共 " + f.Size + " 艘");

                case "1-6/1":
                    if (f.BBV + f.CVL + f.CA != 0 || f.CAV >= 2 || d <= 3)
                        return RouteDecisions.Go("C", "含大型舰或驱逐与海防不足 4 艘");
                    return RouteDecisions.Go("A", "轻型护卫编成");
                case "1-6/G":
                    if (f.CL == 1 && d == 5)
                        return RouteDecisions.Go("F", "轻巡 1 艘，驱逐与海防共 5 艘");
                    return RouteDecisions.Split("F", 75, "K", "其余编成");
                case "1-6/M":
                    if (f.BBV + f.CA + Math.Max(f.CVL, f.CAV) >= 3 || d <= 2)
                        return RouteDecisions.Go("L", "大型舰过多或护卫不足");
                    return RouteDecisions.Scout(f.Adjusted, 3, 28, 30, "L", "J");
            }

            return null;
        }
    }
}
