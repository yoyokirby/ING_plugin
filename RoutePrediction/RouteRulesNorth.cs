namespace Sakuno.KanColle.Amatsukaze.Plugin.RoutePrediction
{
    internal static class RouteRulesNorth
    {
        internal static RouteDecision Decide(string key, RouteFleet f)
        {
            var d = f.Escorts;
            var big = f.Capital;
            var support = f.AV + f.AO + f.AS;
            var raiders = f.CL == 1 && f.DD == 4 && big == 1;
            switch (key)
            {
                case "3-1/C":
                    {
                        if (d <= 1) return RouteDecisions.Go("D", "护卫不足 2 艘");
                        var rest = big >= 3
                            ? RouteDecisions.Go("D", "大型舰")
                            : support == 0 || d == 2
                                ? RouteDecisions.Go("F", "护卫编成")
                                : RouteDecisions.Split("B", 50, "F", "辅助舰");
                        return f.BBV + support + f.CL >= 3
                            ? RouteDecisions.First("B", 50, rest, "航战与辅助舰、轻巡")
                            : rest;
                    }
                case "3-1/D":
                    if (big >= 5 || f.SS == 6) return RouteDecisions.Go("E", "大型舰至少 5 艘或全潜艇 6 艘");
                    return f.AS != 0 && f.SS == 5
                        ? RouteDecisions.Go("G", "潜水母舰与 5 潜艇")
                        : RouteDecisions.Go("F", "其余编成");

                case "3-2/1":
                    return RouteDecisions.Go(
                        big != 0 || f.DD == 6 || (f.CL == 1 && f.DD >= 4) ? "C" : "A",
                        "按大型舰及轻巡驱逐编成判断");
                case "3-2/C":
                    if (f.DD <= 3 || f.Battleships + f.CV >= 2)
                        return RouteDecisions.Go("A", "驱逐不足 4 艘或大型舰过多");
                    if (f.SS != 0) return RouteDecisions.Unknown("含潜水系", "A", "G");
                    if (!f.Fast || f.CL + f.DD + f.AO <= 5)
                        return RouteDecisions.Go("G", "低速或轻巡、驱逐与补给舰不足 6 艘");
                    if (f.Radar == 0)
                        return RouteDecisions.Go("G", "无电探（社区规则与部分样本有差异）");
                    if (f.Fastest && f.Radar >= 4)
                        return RouteDecisions.Go("E", "最速且至少 4 艘装备电探");
                    if (f.Plus)
                        return RouteDecisions.Split("E", 40, "G", "高速+ 以上且装备电探");
                    return f.AO != 0
                        ? RouteDecisions.Split("E", 45, "G", "含补给舰")
                        : RouteDecisions.Go("G", "高速舰队");
                case "3-2/E":
                    return f.Plus
                        ? RouteDecisions.Go("F", "高速+ 以上")
                        : RouteDecisions.Split("D", 17, "F", "高速或以下");
                case "3-2/G":
                    if (f.CV != 0 || f.Battleships + f.CVL >= 2)
                        return RouteDecisions.Go("J", "含正规空母系或大型舰过多");
                    if (f.SS != 0) return RouteDecisions.Unknown("含潜水系", "H", "J");
                    if (f.DD + f.CL + f.AO <= 5 || !f.Fast || f.Radar == 0)
                        return RouteDecisions.Go("H", "编成、航速或电探条件不足");
                    if (f.Plus) return RouteDecisions.Go("F", "高速+ 以上且装备电探");
                    return RouteDecisions.Split("H", f.AO != 0 ? 45 : f.CL != 0 ? 65 : 55, "F",
                        "高速且装备电探，按补给舰和轻巡判定");
                case "3-2/H":
                    return RouteDecisions.Go(
                        f.DD + f.CL + f.AO <= 5 ? "I" : "F",
                        "按驱逐、轻巡和补给舰数量判断");

                case "3-3/A":
                    return RouteDecisions.Go(
                        f.CV != 0 || big >= 4 || raiders ? "C" : "B",
                        "按正规空母和大型舰编成判断");
                case "3-3/B":
                    if (f.SS != 0) return RouteDecisions.Unknown("含潜水系", "D", "F");
                    if (big <= 1 || (big == 2 && d >= 2))
                        return RouteDecisions.Go("F", "满足大型舰上限");
                    return RouteDecisions.Split("D", 50, "F", "其余编成");
                case "3-3/C":
                    if (d <= 1 || f.CV >= 2 || big >= 3)
                        return RouteDecisions.Go("E", "护卫不足或大型舰过多");
                    return RouteDecisions.Go(big == 2 || raiders ? "G" : "E", "按大型舰及护卫组合判断");
                case "3-3/F":
                    if (f.DD <= 1 || f.Battleships >= 3)
                        return RouteDecisions.Go("G", "驱逐不足或战舰系至少 3 艘");
                    if (f.SS != 0) return RouteDecisions.Unknown("含潜水系", "J", "H");
                    return f.CL + f.CAV + f.AV != 0
                        ? RouteDecisions.Go("J", "含轻巡、航巡或水母")
                        : RouteDecisions.Split("J", 50, "H", "其余编成");
                case "3-3/G":
                    if (f.SS != 0) return RouteDecisions.Unknown("含潜水系", "I", "M");
                    if (big <= 3)
                        return RouteDecisions.Go("M", "战舰系与空母系不超过 3 艘");
                    return RouteDecisions.Split("I", big == 4 ? 50 : big == 5 ? 65 : 85, "M",
                        "战舰系与空母系共 " + big + " 艘");
                case "3-3/J":
                    return RouteDecisions.Go(
                        f.DD >= 5 || (f.CL == 1 && f.DD == 4) ? "M" : "K",
                        "按驱逐和轻巡编成判断");
                case "3-3/K":
                    if (big <= 1) return RouteDecisions.Go("M", "大型舰不超过 1 艘");
                    if (big >= 4) return RouteDecisions.Unknown("大型舰过多，未见比例", "L", "M");
                    return RouteDecisions.Split("L", big == 2 ? 25 : 50, "M", "大型舰 " + big + " 艘");

                case "3-4/1":
                    if ((f.CL == 0 && d == 0) || big >= 3)
                        return RouteDecisions.Go("A", "无轻型护卫或大型舰至少 3 艘");
                    if (f.SS != 0 || big == 2)
                        return RouteDecisions.Split("A", 35, "B", "含潜水系或 2 艘大型舰");
                    if (big != 0) return RouteDecisions.Go("B", "大型舰 1 艘");
                    return f.DD >= 3
                        ? RouteDecisions.Go("D", "驱逐至少 3 艘")
                        : RouteDecisions.Split("B", 65, "D", "其余编成");
                case "3-4/C":
                    if ((f.CL == 0 && d == 0) || f.CV >= 3 || big >= 5)
                        return RouteDecisions.Go("B", "无轻型护卫或大型舰过多");
                    if (big == 2) return RouteDecisions.Go("F", "大型舰 2 艘");
                    if (f.AV + f.AO != 0) return RouteDecisions.Go("E", "含水母或补给舰");
                    return f.AS != 0
                        ? RouteDecisions.Unknown("含潜水母舰", "E", "F")
                        : RouteDecisions.Go("F", "其余编成");
                case "3-4/F":
                    {
                        if (big + f.Heavy >= 5)
                            return RouteDecisions.Go("G", "大型舰与重巡系至少 5 艘");
                        var rest = RouteDecisions.Split("G", 15, "M", "其余编成");
                        if (d <= 1) rest = RouteDecisions.First("G", 35, rest, "护卫不足");
                        if (f.CL == 0) rest = RouteDecisions.First("G", 35, rest, "无轻巡");
                        if (f.Battleships + f.CV > 2 || f.CL == 0 || d <= 1)
                            return rest;
                        return f.Plus
                            ? RouteDecisions.Go("J", "高速+ 轻巡护卫队")
                            : RouteDecisions.First("J", 47, rest, "轻巡与双护卫");
                    }
                case "3-4/H":
                    if (f.CV != 0 || f.Battleships + f.CVL >= 2 || f.DD <= 2 || f.CL + f.DD <= 3)
                        return RouteDecisions.Go("G", "未满足轻型编成");
                    if (f.CL + f.DD >= 5) return RouteDecisions.Go("L", "轻巡与驱逐至少 5 艘");
                    return f.CL != 0
                        ? RouteDecisions.Split("G", 35, "L", "含轻巡")
                        : RouteDecisions.Go("G", "无轻巡");
                case "3-4/L":
                    if (f.DD + f.CL + f.Heavy == 6)
                        return RouteDecisions.Go("J", "驱逐、轻巡与重巡系共 6 艘");
                    return big != 0
                        ? RouteDecisions.Unknown("含大型舰", "N", "O")
                        : RouteDecisions.Go("N", "无大型舰");
                case "3-4/M":
                    return f.CL != 0 && f.DD != 0
                        ? RouteDecisions.Go("P", "含轻巡与驱逐")
                        : RouteDecisions.Split("K", 35, "P", "缺少轻巡或驱逐");

                case "3-5/1":
                    if (f.Carriers != 0 || f.Battleships >= 2 || f.Battleships + f.Heavy >= 3 ||
                        f.SS >= 3 || f.CLT != 0)
                    {
                        return RouteDecisions.Go("B", "含空母系、雷巡或超过轻型编成上限");
                    }
                    return f.DD >= 5
                        ? RouteDecisions.Go("F", "驱逐至少 5 艘")
                        : RouteDecisions.Split("B", f.DD == 4 ? 25 : 50, "F", "驱逐不足 5 艘");
                case "3-5/B":
                    if (big >= 5 || f.Carriers >= 4 || f.SS >= 4)
                        return RouteDecisions.Go("A", "大型舰或潜艇过多");
                    if (big + f.Heavy >= 5 || f.Battleships >= 3 || f.Carriers >= 2 || f.CLT >= 2)
                        return RouteDecisions.Go("D", "重型编成");
                    return RouteDecisions.Go(
                        f.Carriers == 0 && f.CL == 1 && f.DD >= 2 ? "E" : "C",
                        "按空母及轻巡护卫组合判断");
                case "3-5/F":
                    if (big != 0 || f.LHA != 0 || f.CL + f.CLT >= 4 || f.Heavy >= 2)
                        return RouteDecisions.Go("E", "超出轻型编成上限");
                    if (f.Heavy != 0) return RouteDecisions.Split("E", 25, "G", "重巡系 1 艘");
                    return f.CL <= 2
                        ? RouteDecisions.Go("G", "轻巡不超过 2 艘")
                        : RouteDecisions.Split("E", 15, "G", "轻巡 3 艘");
                case "3-5/G":
                    return RouteDecisions.Scout(f.Adjusted, 4, 23, 28, "I", "K");
                case "3-5/H":
                    if (big >= 4 || (big >= 2 && f.LHA != 0))
                        return RouteDecisions.Go("J", "大型舰或扬陆舰限制");
                    return RouteDecisions.Scout(f.Scores, 4, 35, 40, "J", "K");
            }

            return null;
        }
    }
}
