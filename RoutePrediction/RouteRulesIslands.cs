using System;

namespace Sakuno.KanColle.Amatsukaze.Plugin.RoutePrediction
{
    internal static class RouteRulesIslands
    {
        internal static RouteDecision Decide(string key, RouteFleet f)
        {
            var d = f.Escorts;
            var big = f.Capital;
            var fleetCarriers = f.Battleships + f.CV;
            var cl = f.CL + f.CT;
            switch (key)
            {
                case "2-1/C":
                case "2-2/C":
                    if (f.Carriers >= 3 || f.BBV >= 2 || (f.AO != 0 && f.SS == 0))
                        return RouteDecisions.Go("B", "空母、航战或补给舰带路");
                    if (f.BBV != 0)
                        return RouteDecisions.Split("B", 70, f.AV + f.AS != 0 ? "E" : "D", "航战 1 艘");
                    return f.AV + f.AS != 0
                        ? RouteDecisions.Go("E", "含水母或潜水母舰")
                        : RouteDecisions.Split("D", 50, "E", "其余编成");
                case "2-1/E":
                    if (big >= 5) return RouteDecisions.Go("F", "战舰系与空母系至少 5 艘");
                    if (f.Size == 6 && big != 0) return RouteDecisions.Go("D", "满编且含战舰系或空母系");
                    if (d == f.Size && d >= 5) return RouteDecisions.Go("H", "全驱逐与海防，至少 5 艘");
                    if (f.CL == 1 && (d == f.Size - 1 || (f.Fast && f.DD == f.Size - 2)) && f.Size >= 5)
                        return RouteDecisions.Go("H", "轻巡 1 艘搭配驱逐护卫");
                    return f.Size == 6
                        ? RouteDecisions.Go("D", "满编")
                        : RouteDecisions.Split("D", 60, "F", "不足 6 艘");
                case "2-1/F":
                    if (big >= 5) return RouteDecisions.Go("G", "战舰系与空母系至少 5 艘");
                    if (f.DD >= 3 || (f.CL != 0 && f.DD >= 2)) return RouteDecisions.Go("H", "满足驱逐带路");
                    return RouteDecisions.Split("G", 40, "H", "其余编成");

                case "2-2/E":
                    if (big >= 4) return RouteDecisions.Go("G", "战舰系与空母系至少 4 艘");
                    if (f.DE >= 2) return RouteDecisions.Go("F", "至少 2 艘海防");
                    if (big != 0)
                        return RouteDecisions.Split("G", 10 + 20 * big, "K", "战舰系与空母系共 " + big + " 艘");
                    if (d >= 3 && f.AS != 0) return RouteDecisions.Go("F", "潜水母舰与至少 3 艘护卫");
                    if (d >= 2 && f.CL != 0 && f.Fast) return RouteDecisions.Go("K", "高速轻巡护卫队");
                    return d >= 2
                        ? RouteDecisions.Split("F", 30, "K", "驱逐与海防至少 2 艘")
                        : RouteDecisions.Split("G", 50, "K", "护卫不足");
                case "2-2/G":
                    if (f.Carriers != 0 || f.DD == 0) return RouteDecisions.Go("H", "含空母系或无驱逐");
                    return RouteDecisions.Split("H", f.Battleships >= 3 ? 70 : 30, "K", "按战舰系数量估算");
                case "2-2/H":
                    if (big >= 4) return RouteDecisions.Split("I", 60, "K", "战舰系与空母系至少 4 艘");
                    if (f.Carriers + f.AV + f.CAV != 0) return RouteDecisions.Go("K", "含空母系、水母或航巡");
                    if (f.SS != 0) return RouteDecisions.Split("I", 70, "K", "含潜水系");
                    if (d == 0) return RouteDecisions.Unknown("无驱逐与海防", "I", "K");
                    return d == 1
                        ? RouteDecisions.Unknown("护卫 1 艘", "I", "J", "K")
                        : RouteDecisions.Unknown("护卫至少 2 艘", "J", "K");

                case "2-3/1":
                    return f.SS + f.AS == f.Size
                        ? RouteDecisions.Go("C", "仅潜水系与潜水母舰")
                        : RouteDecisions.Split("A", 50, "B", "随机出发");
                case "2-3/C":
                    return RouteDecisions.Split("D", 60, "F", "随机分歧");
                case "2-3/D":
                    if (((f.AV != 0 || f.AO != 0) && d >= 2) || (f.AS != 0 && f.SS >= 2))
                        return RouteDecisions.Go("G", "符合辅助舰带路");
                    if (f.SS == f.Size) return RouteDecisions.Split("F", 35, "G", "全潜艇");
                    return RouteDecisions.Split("F",
                        d <= 1 ? 65 : d >= 4 ? 20 : d == 2 ? 50 : 35,
                        "G", "驱逐与海防共 " + d + " 艘");
                case "2-3/F":
                    if (f.Carriers + f.AV != 0)
                        return RouteDecisions.Split("J", 89.5, "G", "含空母系或水母");
                    if (f.AS != 0 && f.SS >= 2)
                        return RouteDecisions.Split("J", f.CL != 0 ? 57.5 : 15, "G", "潜水母舰与至少 2 艘潜艇");
                    return f.CL != 0
                        ? RouteDecisions.Split("J", 82.5, "G", "含轻巡")
                        : RouteDecisions.Three("H", 35, "J", 42.25, "G", "无轻巡");
                case "2-3/G":
                    if (f.SS + f.AS == f.Size)
                        return RouteDecisions.Split("I", 55, "K", "仅潜水系与潜水母舰");
                    if (f.AS != 0 && f.SS >= 2)
                        return RouteDecisions.Split("I", 60, "K", "潜水母舰与至少 2 艘潜艇");
                    if ((f.AV != 0 || f.AO != 0) && d >= 2)
                        return RouteDecisions.Split("I", 65, "K", "水母或补给舰搭配护卫");
                    if (f.CL + d <= 1 || d == 0)
                        return RouteDecisions.Go("K", "轻型护卫不足");
                    return RouteDecisions.Split("I", d >= 3 ? 45 : 35, "K", "驱逐与海防共 " + d + " 艘");
                case "2-3/J":
                    {
                        if (f.SS == f.Size) return RouteDecisions.Split("M", 10, "N", "全潜艇");
                        if (big == 6) return RouteDecisions.Go("L", "全战舰与空母");
                        if (f.CL != 0 && (f.CA == 5 || d >= 4))
                            return RouteDecisions.Go("N", "轻巡搭配重巡或至少 4 艘护卫");
                        var result = f.SS != 0
                            ? RouteDecisions.Split("M", 35, "L", "潜艇")
                            : RouteDecisions.Go("L", "余量");
                        if (f.CL != 0) result = RouteDecisions.First("N", 50, result, "轻巡");
                        if (f.Carriers != 0) result = RouteDecisions.First("N", 65, result, "空母");
                        if (f.AV != 0) result = RouteDecisions.First("N", 65, result, "水母");
                        if (f.CAV != 0) result = RouteDecisions.First("N", 65, result, "航巡");
                        if (f.Heavy >= 4) result = RouteDecisions.First("N", 65, result, "重巡系至少 4 艘");
                        if (d >= 3) result = RouteDecisions.First("N", 85, result, "护卫至少 3 艘");
                        return big == 5 ? RouteDecisions.First("L", 85, result, "战舰系与空母系共 5 艘") : result;
                    }

                case "2-4/B":
                    {
                        if ((f.AO == 1 && f.Heavy == 1 && cl == 1 && d == 3) ||
                            (cl == 1 && d >= 4 && d + cl + f.Heavy == 6) || f.DD == 6)
                        {
                            return RouteDecisions.Go("G", "满足轻型编成带路");
                        }
                        var p = fleetCarriers >= 3 || f.Carriers >= 3 ? 100 :
                            f.CV != 0 || f.Battleships >= 2 ? 70 : f.SS != 0 ? 60 : 40;
                        return RouteDecisions.Split("C", d == 3 ? p * 0.4 : p, "G", "按护卫、大型舰和潜艇依次判定");
                    }
                case "2-4/C":
                    return f.AO != 0 || f.AS != 0
                        ? RouteDecisions.Go("G", "含补给舰或潜水母舰")
                        : RouteDecisions.Split("F", 50, "G", "其余编成");
                case "2-4/F":
                    return RouteDecisions.Split("A",
                        (f.CVL != 0 ? 25 : 100) * (f.DD >= 2 ? 0.25 : 1),
                        "J", "轻母与双驱逐分别判定");
                case "2-4/H":
                    return RouteDecisions.Go(
                        f.Heavy + cl + f.DD == 6 && f.Heavy <= 1 && f.CL != 0 && f.DD >= 4 ? "L" : "I",
                        "按巡洋舰与驱逐组成判断");
                case "2-4/I":
                    {
                        var p = 60 * (f.CVL != 0 ? 0.3 : 1) * (f.CL != 0 ? 0.4 : 1);
                        return RouteDecisions.Split("E", f.DE >= 2 ? 50 + p * 0.5 : p, "K",
                            "按海防、轻母及轻巡依次判定");
                    }
                case "2-4/J":
                    if (big >= 4 || (big <= 2 && f.CV == 0)) return RouteDecisions.Go("L", "大型舰编成带路");
                    return big == 3 || f.CV == 2
                        ? RouteDecisions.Go("M", "大型舰编成带路")
                        : RouteDecisions.Split("L", 35, "M", "正规空母系 1 艘");
                case "2-4/K":
                    {
                        var support = f.AV + f.AO + f.AS;
                        if (f.AO + f.AS >= 2 || (support != 0 && f.DE >= 2))
                            return RouteDecisions.Go("N", "辅助舰带路（部分条件待验证）");
                        if (f.DE >= 2) return RouteDecisions.Unknown("海防至少 2 艘", "N", "L");
                        var p = (d != 0 ? 65 : 35) * (big >= 4 ? 0.5 : 1);
                        var rest = d >= 2
                            ? RouteDecisions.Go("L", "双护卫")
                            : RouteDecisions.Split("L", p, "O", "护卫与大型舰");
                        return support != 0 ? RouteDecisions.First("N", 40, rest, "辅助舰") : rest;
                    }
                case "2-4/L":
                    if (big == 4) return RouteDecisions.Go("M", "战舰系与空母系共 4 艘");
                    if (fleetCarriers <= 2 || (f.CL == 1 && f.DD == 2))
                        return RouteDecisions.Go("P", "符合大型舰上限或轻巡双驱逐");
                    return RouteDecisions.Split("M", 60, "P", "其余编成");

                case "2-5/1":
                    if (f.SS >= 4) return RouteDecisions.Go("B", "至少 4 艘潜艇");
                    if (f.SS != 0) return RouteDecisions.Unknown("含潜水系", "B", "C");
                    if (f.Size <= 2 || f.Carriers != 0 || f.AV >= 2)
                        return RouteDecisions.Go("C", "小编成或含空母系、双水母");
                    if (f.Drums >= 2 || d >= 4 || (f.CL != 0 && d >= 3))
                        return RouteDecisions.Go("B", "运输桶或护卫带路");
                    if (f.Battleships != 0) return RouteDecisions.Go("C", "含战舰系");
                    if (d == 2 && f.Heavy <= 3 && f.CL == 0)
                        return RouteDecisions.Go("C", "双护卫且无轻巡");
                    if (d == 1 && f.CL >= 3) return RouteDecisions.Go("B", "单护卫与至少 3 艘轻巡");
                    if (d == 1 && (f.CL == 0 || f.Heavy == 2))
                        return RouteDecisions.Go("C", "单护卫与巡洋舰组合");
                    if (d == 0 && f.Light - f.CT + f.AV != 0 && f.Heavy >= 2)
                        return RouteDecisions.Go("C", "无护卫且含巡洋舰或水母");
                    return RouteDecisions.Split("B", d != 0 ? 80 : 15, "C", "按护卫数量判定");
                case "2-5/B":
                    return RouteDecisions.Go(f.SS >= 3 ? "A" : "F", "潜艇 " + f.SS + " 艘");
                case "2-5/C":
                    if (f.Battleships >= 3 || f.Carriers >= 3)
                        return RouteDecisions.Go("D", "战舰系或空母系至少 3 艘");
                    if (f.DD >= 2 && (f.CL != 0 || f.CAV >= 2))
                        return RouteDecisions.Go("E", "双驱逐搭配轻巡或双航巡");
                    return RouteDecisions.Split("D", 30, "E", "其余编成");
                case "2-5/E":
                    if (f.Battleships != 0) return RouteDecisions.Go("G", "含战舰系");
                    if (f.CL != 0 && f.DD >= 4) return RouteDecisions.Go("I", "轻巡搭配至少 4 驱逐");
                    if (f.CV + f.Heavy >= 2)
                        return RouteDecisions.Go("G", "正规空母系与重巡系合计至少 2 艘");
                    return f.Fast && f.CL != 0 && f.DD >= 3
                        ? RouteDecisions.Go("I", "高速轻巡与至少 3 驱逐")
                        : RouteDecisions.Go("G", "其余编成");
                case "2-5/F":
                    if (!f.Fast) return RouteDecisions.Go("J", "含低速舰");
                    if (f.DD >= 3 || (f.CL != 0 && f.DD >= 2))
                        return RouteDecisions.Go("E", "高速驱逐护卫队");
                    if (f.Battleships >= 3) return RouteDecisions.Go("J", "战舰系至少 3 艘");
                    return RouteDecisions.Split("E", f.DD == 2 ? 50 : 35, "J", "驱逐 " + f.DD + " 艘");
                case "2-5/G":
                    if ((f.DD >= 4 && big <= 1) || (f.DD == 3 && f.CL != 0 && big == 0))
                        return RouteDecisions.Go("I", "轻型驱逐护卫队");
                    return RouteDecisions.Scout(f.Scores, 1, 35, 41, "K", "L");
                case "2-5/I":
                    {
                        var score = f.Scores[0];
                        if (score < 31 || score >= 34)
                            return RouteDecisions.Scout(f.Scores, 1, 31, 34, "H", "O");
                        return RouteDecisions.Split("O", score < 33 ? 35 : 65, "H",
                            "索敌 ×1 为 " + score.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture) +
                            "，31 至不足 34 随机");
                    }
                case "2-5/J":
                    {
                        if (f.Scores[0] < 42) return RouteDecisions.Go("H", "索敌 ×1 不足 42");
                        var rest = f.SS != 0 || (f.DE < 3 && f.Battleships > 3)
                            ? RouteDecisions.Unknown("潜艇或大型舰编成", "M", "O")
                            : f.DE >= 3
                                ? RouteDecisions.Go("M", "海防至少 3 艘（待验证）")
                                : RouteDecisions.Go("O", "编成满足条件");
                        return f.Scores[0] >= 49
                            ? rest
                            : RouteDecisions.First("H", null, rest, "索敌 ×1 在 42 至不足 49");
                    }
                case "2-5/L":
                    if (f.CL != 0 && f.DD >= 2)
                        return RouteDecisions.Go("O", "轻巡与至少 2 驱逐");
                    return RouteDecisions.Split("N", big != 0 ? 60 : 40, "O", "按有无战舰系或空母系判定");
            }

            return null;
        }
    }
}
