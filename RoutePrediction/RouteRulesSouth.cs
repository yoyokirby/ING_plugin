using System.Collections.Generic;
using System.Linq;

namespace Sakuno.KanColle.Amatsukaze.Plugin.RoutePrediction
{
    internal static class RouteRulesSouth
    {
        internal static RouteDecision Decide(string key, RouteFleet f, List<string> path, int stage)
        {
            var big = f.Capital;
            var large = f.Battleships + f.CV;
            var d = f.Escorts;
            switch (key)
            {
                case "5-1/1":
                    if (big >= 5) return RouteDecisions.Go("A", "大型舰至少 5 艘");
                    if ((f.Heavy >= 4 && f.CL != 0) ||
                        (f.Heavy >= 2 && f.CL == 1) ||
                        (f.DD >= 2 && big <= 2))
                    {
                        return RouteDecisions.Go("B", "巡洋舰或驱逐带路");
                    }
                    if (f.DD >= 2 && f.CL != 0 && f.CV == 0)
                        return RouteDecisions.Split("A", 25, "B", "轻巡与双驱逐，无正规空母");
                    return RouteDecisions.Split("A", big >= 4 ? 90 : 75, "B", "按大型舰数量判断");
                case "5-1/B":
                    if (f.CV != 0 || f.CVL >= 2)
                        return RouteDecisions.Go("E", "含正规空母系或双轻母");
                    if (f.Battleships <= 2) return RouteDecisions.Go("C", "战舰系不超过 2 艘");
                    if (f.CL == 1) return RouteDecisions.Go("E", "轻巡 1 艘");
                    return f.DD >= 2
                        ? RouteDecisions.Go("C", "驱逐至少 2 艘")
                        : RouteDecisions.Unknown("其余编成", "C", "E");
                case "5-1/F":
                    if (f.Fastest) return RouteDecisions.Go("J", "全队最速（优先级待验证）");
                    if (f.SS == f.Size) return RouteDecisions.Go("G", "全潜艇（待验证）");
                    if (big >= 4) return RouteDecisions.Go("H", "大型舰至少 4 艘");
                    if (big == 3) return RouteDecisions.Unknown("大型舰 3 艘", "G", "H", "J");
                    if (f.CL != 0) return RouteDecisions.Go(f.DD >= 2 ? "J" : "G", "含轻巡，按驱逐数判定");
                    if (f.DD >= 4) return RouteDecisions.Go("J", "驱逐至少 4 艘");
                    if (f.DD >= 2)
                        return RouteDecisions.Split("G", f.DD == 3 ? 5 : 40, "J", "驱逐 " + f.DD + " 艘");
                    return RouteDecisions.Go(f.DD != 0 ? "G" : "H", "驱逐不足 2 艘（待验证）");
                case "5-1/G":
                    if (big >= 5) return RouteDecisions.Go("I", "大型舰至少 5 艘");
                    if ((f.Heavy >= 2 && f.Plus) ||
                        (f.Heavy >= 4 && f.Heavy + f.CL + f.DD == 6))
                    {
                        return RouteDecisions.Go("J", "重巡系带路");
                    }
                    if (f.Heavy >= 4) return RouteDecisions.Split("J", 75, "I", "重巡系至少 4 艘");
                    if (f.CV != 0) return RouteDecisions.Split("J", 35, "I", "含正规空母系");
                    if (f.Heavy >= 2 && f.DD >= 2)
                        return RouteDecisions.Go("J", "双重巡系与双驱逐");
                    if (f.Heavy >= 2)
                        return RouteDecisions.Split("J", f.Heavy == 3 ? 35 : 85, "I",
                            "重巡系 " + f.Heavy + " 艘");
                    if (f.DD >= 2 && (big <= 2 || (f.CVL == 0 && f.CL != 0)))
                        return RouteDecisions.Go("J", "满足驱逐带路");
                    return RouteDecisions.Split("J", f.CL == 1 && f.DD <= 1 ? 85 : 35, "I",
                        "按轻巡和驱逐数量判定");

                case "5-2/1":
                    {
                        var rest = f.Battleships >= 4
                            ? RouteDecisions.Unknown("战舰系至少 4 艘", "A", "B")
                            : RouteDecisions.Go("B", "余量");
                        if (f.CV >= 3) rest = RouteDecisions.First("A", 50, rest, "正规空母系");
                        if (big >= 5)
                            rest = RouteDecisions.First("A", big == 6 ? 80 : 65, rest, "大型舰");
                        if (f.SS != 0)
                            rest = RouteDecisions.First("A", f.SS <= 2 ? 35 : f.SS == 3 ? 55 : 70,
                                rest, "潜艇");
                        return rest;
                    }
                case "5-2/C":
                    if (f.Has("翔鶴") && f.Has("瑞鶴"))
                    {
                        return RouteDecisions.Go(
                            f.DD >= 2 && (f.Heavy >= 2 || f.Fast) ? "D" : "E",
                            "翔鹤与瑞鹤带路");
                    }
                    if (f.Battleships + f.CLT != 0)
                        return RouteDecisions.Go("E", "含战舰系或雷巡");
                    if (f.DD >= 2)
                    {
                        if (f.Carriers == 0) return RouteDecisions.Go("E", "无空母系");
                        if (f.Heavy >= 2) return RouteDecisions.Go("D", "双驱逐与双重巡系");
                        if (f.CV != 0 || f.CVL >= 3)
                            return RouteDecisions.Go("E", "含正规空母系或至少 3 轻母");
                        if (f.Fast && (f.Heavy != 0 || f.CVL == 2))
                            return RouteDecisions.Go("D", "高速双驱逐与重巡系或双轻母");
                    }
                    else if (f.CV != 0 || f.CVL >= 4)
                    {
                        return RouteDecisions.Go("E", "驱逐不足且含正规空母系或至少 4 轻母");
                    }
                    if (f.Has("夕張") && f.DD + f.Heavy + f.AO + f.CVL == 5)
                        return RouteDecisions.Go("D", "夕张特殊编成");
                    if (f.Has("祥鳳") && f.DD + f.Heavy + f.AO + f.CL + f.CT == 5)
                        return RouteDecisions.Go("D", "祥凤特殊编成");
                    return RouteDecisions.Go("E", "其余编成");
                case "5-2/D":
                    {
                        var shouhou = f.Has("祥鳳");
                        var yuubari = f.Has("夕張");
                        if (shouhou && yuubari)
                            return RouteDecisions.Go(f.DD == 2 && (f.CA == 2 || f.AO == 2) ? "G" : "F",
                                "祥凤与夕张");
                        if (shouhou && f.DD == 3 &&
                            ((f.CA == 1 && f.CL + f.AO == 1) || f.AO == 2))
                        {
                            return RouteDecisions.Go("G", "祥凤与 3 驱逐");
                        }
                        if (yuubari && ((f.DD + f.AO == 5 && f.DD >= 3) ||
                            (f.DD == 2 && f.AO != 0 && f.CA != 0 && f.AO + f.CA == 3)))
                        {
                            return RouteDecisions.Go("G", "夕张特殊编成");
                        }
                        return RouteDecisions.Go("F", "不满足特殊编成");
                    }
                case "5-2/F":
                    {
                        if (f.Adjusted[1] < 63) return RouteDecisions.Go("H", "索敌 ×2 不足 63");
                        var rest = f.Battleships <= 2 && f.Carriers <= 2
                            ? RouteDecisions.Go("O", "大型舰数量达标")
                            : large >= 5
                                ? RouteDecisions.Go("I", "战舰系与正规空母系至少 5 艘")
                                : RouteDecisions.Split("I", 75, "O", "其余编成");
                        return f.Adjusted[1] >= 70
                            ? rest
                            : RouteDecisions.First("H", null, rest, "索敌 ×2 在 63 至不足 70");
                    }
                case "5-2/G":
                    return RouteDecisions.Unknown("随机分歧，比例未明", "J", "L");
                case "5-2/L":
                    return f.Plus
                        ? RouteDecisions.Go("K", "高速+ 以上（待验证）")
                        : RouteDecisions.Scout(f.Scores, 2, 60, 62, "M", "K");

                case "5-3/1":
                    if (f.Plus) return RouteDecisions.Go("D", "高速+ 以上");
                    if (big >= 3 || (big == 2 && !f.Fast))
                        return RouteDecisions.Go("C", "重型编成");
                    return f.SS != 0
                        ? RouteDecisions.Split("C", 40, "D", "含潜水系")
                        : RouteDecisions.Go("D", "其余编成");
                case "5-3/B":
                    return RouteDecisions.Split("A", 65, "F", "随机分歧（比例待验证）");
                case "5-3/E":
                    if (f.SS != 0 || (big != 0 && f.DD <= 1))
                        return RouteDecisions.Unknown("含潜艇或大型舰且驱逐不足", "B", "Q");
                    if (f.CL != 0 || f.Heavy >= 4 || f.DD >= 4)
                        return RouteDecisions.Go("Q", "轻巡、重巡系或驱逐带路");
                    return RouteDecisions.Unknown("其余编成", "Q", "B");
                case "5-3/G":
                    if (f.SS != 0 || f.BBV != 0 || f.CV != 0)
                        return RouteDecisions.Go("J", "含潜艇、航战或正规空母系");
                    if (f.DD == 0 || f.CVL >= 2) return RouteDecisions.Go("I", "无驱逐或双轻母");
                    if (f.CVL != 0) return RouteDecisions.Go("J", "轻母 1 艘");
                    return RouteDecisions.Go(
                        f.DD >= 2 &&
                        f.Ships.Count(s => s != null && s.Type == 9 && s.Speed < 10) >= 2
                            ? "J" : "I",
                        "按驱逐及低速战舰数量判断");
                case "5-3/I":
                    if (f.CVL != 0 || f.Battleships >= 3)
                        return RouteDecisions.Go("J", "含轻母或至少 3 艘战舰系");
                    if (f.DD >= 3 || (f.DD == 2 && (f.CL + f.CT != 0 || f.Battleships < 2)))
                        return RouteDecisions.Go("O", "驱逐护卫带路");
                    if (f.DD == 2) return RouteDecisions.Go("J", "双驱逐与双战舰系");
                    if (f.CL + f.CT != 0)
                    {
                        if (f.Heavy >= 4 && f.DD + f.CL + f.CT + f.Heavy == 6)
                            return RouteDecisions.Go("O", "重巡系与轻巡护卫");
                        return RouteDecisions.Split("J", 65, "O", "含轻巡或练巡");
                    }
                    return f.Battleships != 0
                        ? RouteDecisions.Go("J", "含战舰系")
                        : RouteDecisions.Unknown("其余编成，资料存在分歧", "J", "O");
                case "5-3/J":
                    if (f.SS != 0) return RouteDecisions.Unknown("含潜水系", "L", "M", "N");
                    if (f.CV != 0 || f.CVL >= 2 || big >= 4)
                        return RouteDecisions.Go("M", "空母或大型舰限制");
                    if (f.CVL != 0 && f.BB >= 2)
                        return RouteDecisions.Go("N", "轻母与双战舰");
                    if (f.CVL == 0 || f.BBV != 0 || f.DD <= 1)
                        return RouteDecisions.Unknown("无轻母、含航战或驱逐不足", "L", "N");
                    return RouteDecisions.Go(
                        f.DD >= 3 || f.CL != 0 || f.Heavy >= 3 ? "L" : "N",
                        "按驱逐及巡洋舰编成判断");
                case "5-3/K":
                    if (f.DD >= 4 || (f.DD >= 3 && f.CL != 0))
                        return RouteDecisions.Go("H", "驱逐护卫带路");
                    if (f.DD >= 2 && (f.BBV != 0 || f.AO != 0 || f.AS != 0 || f.Plus ||
                        f.Drums >= 2 || f.Landing >= 2))
                    {
                        return RouteDecisions.Go("H", "双驱逐与辅助舰、航速或运输装备条件达标");
                    }
                    return RouteDecisions.Go("E", "未满足绕行条件");

                case "5-4/1":
                    if (f.Carriers != 0) return RouteDecisions.Go("B", "含空母系");
                    if (f.Battleships >= 3 || f.Heavy >= 5)
                        return RouteDecisions.Go("A", "大型舰或重巡系过多");
                    if (f.Drums + f.Landing >= 5)
                        return RouteDecisions.Go("B", "运输桶与大发搭载舰数合计至少 5");
                    return RouteDecisions.Go(
                        f.DD >= 4 || (f.DD == 3 && f.CL == 1) ? "B" : "A",
                        "按驱逐和轻巡数量判断");
                case "5-4/A":
                    return RouteDecisions.Go(
                        f.SS != 0 || f.DD >= 2 || f.Heavy >= 3 || f.Battleships >= 5 ? "D" : "F",
                        "按潜艇及主力舰编成判断");
                case "5-4/B":
                    if (f.Carriers != 0 || f.SS != 0)
                        return RouteDecisions.Go("C", "含空母系或潜艇");
                    if ((f.Battleships != 0 && !f.Fast) || f.BB + f.BBV >= 2)
                        return RouteDecisions.Go("D", "低速战舰编成或战舰与航战至少 2 艘");
                    if (f.Plus || f.DD >= 3)
                        return RouteDecisions.Go("E", "高速+ 以上或驱逐至少 3 艘");
                    return f.DD != 0
                        ? RouteDecisions.Unknown("驱逐 1 至 2 艘", "D", "E")
                        : RouteDecisions.Go("D", "无驱逐");
                case "5-4/D":
                    return RouteDecisions.Go(
                        f.SS != 0 || f.BB >= 2 || f.Battleships >= 3 || f.DD <= 1 ? "F" : "E",
                        "按潜艇、战舰与驱逐数判断");
                case "5-4/G":
                    if (f.SS != 0 || f.Battleships >= 4)
                        return RouteDecisions.Go("K", "含潜艇或至少 4 艘战舰系（待验证）");
                    return f.CV <= 2
                        ? RouteDecisions.Go("L", "正规空母系不超过 2 艘")
                        : RouteDecisions.Split("K", 65, "L", "正规空母系至少 3 艘");
                case "5-4/L":
                    {
                        var rest = f.Plus
                            ? RouteDecisions.Go("P", "高速+ 以上")
                            : RouteDecisions.Scout(f.Scores, 2, 56, 60, "N", "P");
                        return large >= 5
                            ? RouteDecisions.First("N", null, rest, "战舰系与正规空母系至少 5 艘")
                            : rest;
                    }
                case "5-4/M":
                    {
                        var rest = f.Plus
                            ? RouteDecisions.Go("P", "高速+ 以上")
                            : RouteDecisions.Scout(f.Scores, 2, 41, 45, "O", "P");
                        return f.SS != 0 ? RouteDecisions.First("O", null, rest, "含潜艇") : rest;
                    }

                case "5-5/1":
                    return RouteDecisions.Go(
                        f.DD >= 4 || f.Drums >= 4 || f.Landing >= 4 ? "A" : "B",
                        "按驱逐及运输装备搭载舰数判断");
                case "5-5/B":
                    return RouteDecisions.Go(
                        f.CV >= 3 || f.Battleships + f.CLT >= 4 || f.DD <= 1 ? "K" : "F",
                        "按大型舰、雷巡和驱逐数量判断");
                case "5-5/E":
                    return RouteDecisions.Go(
                        f.Fastest || (f.DD >= 2 && f.Plus) ? "H" : "G",
                        "按航速与驱逐数量判断");
                case "5-5/H":
                    if (f.Fastest) return RouteDecisions.Go("N", "全队最速");
                    if (big >= 4) return RouteDecisions.Go("P", "大型舰至少 4 艘");
                    return RouteDecisions.Go(f.Plus || f.DD >= 2 ? "N" : "L",
                        "按航速与驱逐数量判断");
                case "5-5/I":
                    return RouteDecisions.Go(big == 3 && f.DD >= 2 ? "L" : "M",
                        "按大型舰与驱逐数量判断");
                case "5-5/M":
                    if (path.Contains("N")) return RouteDecisions.Go("O", "已通过 N");
                    return RouteDecisions.Go(big >= 4 || f.DD <= 1 ? "L" : "O",
                        "按大型舰与驱逐数量判断");
                case "5-5/N":
                    if (path.Contains("M")) return RouteDecisions.Go("O", "已通过 M");
                    if (f.Plus || f.AO != 0) return RouteDecisions.Go("O", "高速+ 以上或含补给舰");
                    return RouteDecisions.Go(f.CV != 0 || big >= 3 || f.DD <= 1 ? "M" : "O",
                        "按大型舰与驱逐数量判断");
                case "5-5/O":
                    {
                        if (f.Plus) return RouteDecisions.Go("S", "高速+ 以上");
                        var rest = RouteDecisions.Scout(f.Scores, 2, 63, 66, "R", "S");
                        return f.SS != 0 ? RouteDecisions.First("R", 35, rest, "含潜艇") : rest;
                    }
                case "5-5/P":
                    {
                        if (f.Fastest || (f.Plus && big <= 5))
                            return RouteDecisions.Go("S", "高速带路条件达标");
                        var rest = RouteDecisions.Scout(f.Scores, 2, 73, 80, "Q", "S");
                        if (f.SS != 0) rest = RouteDecisions.First("Q", 35, rest, "含潜艇");
                        return big >= 5
                            ? RouteDecisions.First("Q", 35, rest, "大型舰至少 5 艘")
                            : rest;
                    }

                case "5-6/":
                    return RouteDecisions.Go(
                        f.AV + f.LHA != 0 || f.DE >= 2 || (f.Battleships >= 2 && !f.Fast) ? "1" : "2",
                        "按辅助舰、海防与战舰航速选起点");
                case "5-6/1":
                    if (f.CV != 0 || d <= 1 || (f.Battleships >= 2 && d == 2))
                        return RouteDecisions.Go("A1", "正规空母系或护卫不足");
                    return RouteDecisions.Go(
                        f.AV + f.LHA >= 2 || f.DE >= 3 || d >= 4 ? "A" : "A2",
                        "按水母、扬陆舰和护卫数量判断");
                case "5-6/A":
                    return RouteDecisions.Go(
                        f.Battleships + f.CVL != 0 || f.Has("あきつ丸") || (f.Heavy != 0 && !f.Fast)
                            ? "B" : "C2",
                        "按大型舰、秋津丸与航速判断");
                case "5-6/A2":
                    if (!f.Fast || f.CV != 0 || f.Heavy >= 2 || d <= 1)
                        return RouteDecisions.Go("B", "航速或轻型编成条件不满足");
                    return RouteDecisions.Go(
                        f.Battleships != 0 && big >= 2 && f.CL + d <= 3 ? "B" : "C",
                        "按战舰系与轻型护卫数量判断");
                case "5-6/B":
                    {
                        if (f.BBV == 2 && d == 4) return RouteDecisions.Go("C2", "双航战与 4 艘护卫");
                        if (f.CV != 0) return RouteDecisions.Go("C1", "含正规空母系");
                        var n = big + (f.Has("あきつ丸") ? 1 : 0);
                        if (f.Fast)
                        {
                            if (n <= 1 || f.AV + f.LHA != 0) return RouteDecisions.Go("C", "高速带路");
                            return RouteDecisions.Go(
                                f.CL != 0 && d >= 2 || d >= 4 ? "C1" : "C",
                                "高速，按轻巡与护卫组合判断");
                        }
                        return RouteDecisions.Go(
                            (n == 0 && d >= 2) || (n == 1 && d == 3) ? "C" : "C1",
                            "低速，按大型舰与护卫数量判断");
                    }
                case "5-6/C1":
                    return path.Contains("A")
                        ? RouteDecisions.Go("C2", "经过 A")
                        : RouteDecisions.Go("C", "未经过 A");
                case "5-6/E":
                    {
                        var threshold = f.Battleships != 0 ? 65 : 58;
                        return RouteDecisions.Scout(f.Scores, 4, threshold, threshold, "F", "G");
                    }
                case "5-6/J":
                    return RouteDecisions.Go(
                        f.CV >= 2 && !f.Fast || f.DD < 2 ? "K1" : "K",
                        "按航速、正规空母与驱逐数量判断");
                case "5-6/K":
                    return RouteDecisions.Go(
                        big <= 2 && f.CL != 0 && f.Fast ? "L" : "K2",
                        "按高速轻巡编成判断");
                case "5-6/L":
                    return RouteDecisions.Scout(f.Scores, 4, 80, 80, "M", "N");
                case "5-6/Q":
                    if (stage < 4) return RouteDecisions.Go("Q2", "后段路线尚未开放");
                    if (f.Plus || (f.CL != 0 && f.DD >= 3 && f.Fast))
                        return RouteDecisions.Go("W", "高速+ 或高速轻巡与 3 驱逐");
                    return RouteDecisions.Go(
                        f.CV >= 3 || (f.Battleships >= 2 && f.CL == 0) || f.DD <= 1 ? "Q2" : "U",
                        "按大型舰和护卫判断");
                case "5-6/Q1":
                    return RouteDecisions.Unknown("索敌门槛未确定", "S", f.DD >= 2 ? "T" : "Q2");
                case "5-6/Q2":
                    return path.Contains("P")
                        ? RouteDecisions.Go("T", "经过 P")
                        : RouteDecisions.Go("V", "经过 Q");
                case "5-6/V":
                    return RouteDecisions.Go(
                        big >= 4 || f.CV >= 3 || f.DD <= 1 ? "W" : "X",
                        "按大型舰和驱逐数量判断");
                case "5-6/X":
                    return RouteDecisions.Scout(f.Scores, 4, 88, 88, "Y", "Z");
            }

            return null;
        }
    }
}
