using System;
using System.Collections.Generic;
using System.Linq;

namespace Sakuno.KanColle.Amatsukaze.Plugin.RoutePrediction
{
    internal static class RouteRulesSouthwest
    {
        static readonly string[] TaiyoNames = { "春日丸", "大鷹", "八幡丸", "雲鷹", "神鷹" };
        static readonly string[] HistoricalNames = { "足柄", "妙高", "高雄" };

        internal static RouteDecision Decide(string key, RouteFleet f, int stage)
        {
            var d = f.Escorts;
            var big = f.Capital;
            var large = f.Battleships + f.CV;
            switch (key)
            {
                case "7-1/1":
                    if (f.SS != 0)
                    {
                        return f.Size >= 5
                            ? RouteDecisions.Unknown("含潜艇，至少 5 艘", "B", "D")
                            : RouteDecisions.Unknown("含潜艇，至多 4 艘", "B", "D", "F");
                    }
                    if (f.Size == 6 || big != 0)
                        return RouteDecisions.Go("B", "满编或含大型舰");
                    return RouteDecisions.Go(f.Size == 5 || f.AO != 0 ? "D" : "F",
                        "按舰数与补给舰判断");
                case "7-1/B":
                    if (large != 0 || f.CVL >= 2 || f.Heavy >= 3)
                        return RouteDecisions.Go("A", "重型编成");
                    return d >= 2
                        ? RouteDecisions.Go("C", "驱逐与海防至少 2 艘")
                        : RouteDecisions.Unknown("护卫不足 2 艘", "A", "C");
                case "7-1/D":
                    if (d == 5 || (d == 4 &&
                        ((f.CL == 1 && f.DD == 4) || f.CT != 0 || f.AO != 0 || f.DE == 3)))
                    {
                        return RouteDecisions.Go("E", "护卫编成达标");
                    }
                    if (d == 4 && f.AV != 0)
                        return RouteDecisions.Unknown("水母搭配 4 艘护卫", "C", "E");
                    return RouteDecisions.Go(f.AO != 0 && f.DE == 3 ? "E" : "C",
                        "按补给与海防数量判断");
                case "7-1/H":
                    if ((f.CL == 1 && f.DD >= 4) || (f.DD != 0 && f.DE >= 3))
                        return RouteDecisions.Go("K", "反潜护卫编成");
                    return big >= 3
                        ? RouteDecisions.Go("J", "大型舰至少 3 艘")
                        : RouteDecisions.Unknown("倾向 K，比例未明", "I", "J", "K");

                case "7-2/1":
                    if (f.SS != 0 || d <= 1)
                        return RouteDecisions.Go("A", "含潜艇或护卫不足");
                    if (f.Size == 6)
                    {
                        return RouteDecisions.Go(
                            f.CV >= 2 || large >= 4 || f.CL + f.CT >= 3 ? "A" : "B",
                            "满编，按大型舰与轻巡判断");
                    }
                    if (f.Size == 5)
                    {
                        if (f.CV >= 3) return RouteDecisions.Go("A", "正规空母系至少 3 艘");
                        return RouteDecisions.Go(
                            large != 0 || f.CL + f.CT >= 2 || f.DE <= 2 ? "B" : "C",
                            "5 艘舰船，按大型舰与海防判断");
                    }
                    return RouteDecisions.Go(large != 0 || d <= 2 ? "B" : "C",
                        "小编成，按大型舰与护卫判断");
                case "7-2/C":
                    if (f.AO != 0 || f.SS != 0 || large >= 2 || (f.Size == 6 && large != 0))
                        return RouteDecisions.Go("D", "含补给舰、潜艇或超过大型舰上限");
                    if (f.Size == 6)
                        return RouteDecisions.Go(d >= 4 ? "E" : "D", "满编，护卫 " + d + " 艘");
                    if (f.Size == 5)
                        return RouteDecisions.Go(d >= 4 || f.DE >= 3 ? "E" : "D",
                            "5 艘舰船，按护卫与海防数量判断");
                    return RouteDecisions.Go(d >= 3 || f.DE >= 2 ? "E" : "D",
                        "小编成，按护卫与海防数量判断");
                case "7-2/D":
                    if (f.Plus) return RouteDecisions.Go("I", "高速+ 以上");
                    if (big >= 4 || (big == 3 && !f.Fast))
                        return RouteDecisions.Go("H", "大型舰与航速限制");
                    return big == 2 && !f.Fast
                        ? RouteDecisions.Split("H", 35, "I", "低速与双大型舰")
                        : RouteDecisions.Go("I", "其余编成");
                case "7-2/E":
                    if (f.Size <= 5 || d >= 5 || f.DE == 3)
                        return RouteDecisions.Go("G", "满足舰数或护卫条件");
                    return RouteDecisions.Scout(f.Scores, 4, 47, 47, "F", "G");
                case "7-2/I":
                    if (f.AO != 0 || (f.AV != 0 && d >= 3))
                        return RouteDecisions.Go("J", "补给舰或水母护卫带路");
                    return RouteDecisions.Scout(f.Scores, 4, 63, 69, "L", "M");

                case "7-3/A":
                    {
                        if (f.Size == 1) return RouteDecisions.Go("C", "单舰");
                        if (f.Carriers != 0 || d == 0 || (stage == 1 && f.Size >= 5) ||
                            (!f.Has("羽黒") && f.Battleships != 0))
                        {
                            return RouteDecisions.Go("B", "舰种或阶段限制");
                        }
                        if (f.Has("羽黒") && f.Has("神風"))
                            return RouteDecisions.Go("C", "羽黑与神风带路");
                        if (f.AO != 0 && d >= 3)
                            return RouteDecisions.Go("C", "补给舰与至少 3 护卫");
                        if (f.CA == 0) return RouteDecisions.Go("B", "无重巡");
                        if (f.Size <= 3)
                        {
                            return RouteDecisions.Go(
                                f.CA + f.CL + d == f.Size ? "C" : "B",
                                "小编成舰种判定");
                        }
                        if (!f.Has("羽黒") && !f.Fast)
                            return RouteDecisions.Go("B", "无羽黑且含低速舰");
                        return RouteDecisions.Go(
                            d >= 3 || (f.Size == 4 && f.CL == 1 && d == 2) ? "C" : "B",
                            "按舰数与护卫组合判断");
                    }
                case "7-3/C":
                    {
                        if (big != 0 || d == 0) return RouteDecisions.Go("D", "含大型舰或无护卫");
                        var pair = f.Has("羽黒") && f.Has("神風");
                        if (f.Size >= 5)
                        {
                            if (stage == 1 || d <= 1)
                                return RouteDecisions.Go("D", "第一阶段或护卫不足");
                            if (f.Fastest) return RouteDecisions.Go("I", "全队最速");
                            if (f.Size == 6)
                            {
                                return RouteDecisions.Go(
                                    f.Plus && f.Heavy + f.CLT + f.AV < 3 ? "I" : "D",
                                    "满编，按航速和巡洋舰数判断");
                            }
                            if (pair)
                            {
                                return RouteDecisions.Go(
                                    f.Has("足柄") || f.Plus || f.CL != 0 ? "I" : "D",
                                    "羽黑与神风带路");
                            }
                            if ((f.DD >= 4 || (f.CL == 1 && f.DD == 3)) && f.Plus)
                                return RouteDecisions.Go("I", "高速+ 轻型护卫队");
                            return RouteDecisions.Go(
                                f.CA == 1 && f.CL == 1 && f.DD == 3 && f.Fast ? "I" : "D",
                                "高速重巡、轻巡与 3 驱逐判定");
                        }
                        if (f.Size == 4)
                        {
                            if (pair)
                            {
                                if (stage >= 2 && f.Fastest)
                                    return RouteDecisions.Go("I", "第二阶段最速史实编成");
                                return RouteDecisions.Go(
                                    f.Heavy < 3 &&
                                    (f.Has("足柄") || f.Has("妙高") || d >= 2) ? "E" : "D",
                                    "羽黑与神风带路");
                            }
                            return RouteDecisions.Go(
                                (f.Has("神風") && d == 4) || (f.Has("羽黒") && d == 3) ? "E" : "D",
                                "史实舰与护卫判定");
                        }
                        return RouteDecisions.Go(
                            f.Size <= 2 ||
                            (f.CA + d == 3 && (f.Heavy <= 1 || pair)) ? "E" : "D",
                            "小编成舰种判定");
                    }
                case "7-3/D":
                    if (stage == 1)
                    {
                        return RouteDecisions.Go(
                            big != 0 || f.Heavy >= 4 || f.CAV >= 2 || f.Size == 6 ? "F" : "E",
                            "第一阶段编成判断");
                    }
                    return RouteDecisions.Go(
                        f.Battleships >= 3 || f.Carriers >= 3 || f.CAV >= 3 ? "F" : "G",
                        "第二阶段编成判断");
                case "7-3/G":
                    if ((f.AO != 0 || f.AV >= 2) && d >= 2 && f.CA == 0)
                        return RouteDecisions.Go("H", "辅助舰护卫带路");
                    if (f.SS != 0) return RouteDecisions.Go("I", "含潜艇");
                    if (big != 0) return RouteDecisions.Go("J", "含大型舰");
                    if (f.Has("神風") && f.Has("羽黒"))
                    {
                        if (f.Size <= 4) return RouteDecisions.Go("P", "小编成，含神风与羽黑");
                        if (f.DD <= 2 || !f.Fast)
                            return RouteDecisions.Go("J", "驱逐不足或低速");
                        if (f.Plus) return RouteDecisions.Go("P", "高速+ 史实舰队");
                        if (f.Heavy >= 3)
                        {
                            var count = HistoricalNames.Count(name => f.Has(name));
                            return RouteDecisions.Go(count == 2 ? "K" : "J", "史实重巡 " + count + " 艘");
                        }
                        return RouteDecisions.Go(f.Has("足柄") ? "P" : "K", "按是否含足柄判断");
                    }
                    return RouteDecisions.Go(
                        !f.Fast || f.DD <= 2 || f.Heavy >= 3 ? "J" : "I",
                        "按航速、驱逐与重巡系数量判断");
                case "7-3/I":
                    if (f.SS != 0 || big != 0 || f.Heavy >= 3 || d == 0)
                        return RouteDecisions.Go("J", "不满足轻型护卫限制");
                    if (f.Has("羽黒") && f.Has("神風"))
                    {
                        if (d >= 3)
                            return RouteDecisions.Go(f.Plus ? "J" : "M", "羽黑与神风，护卫至少 3 艘");
                        return RouteDecisions.Go(d == 2 && f.Fastest ? "M" : "L",
                            "羽黑与神风，按航速判断");
                    }
                    if (f.DD >= 3 && f.Fastest)
                        return RouteDecisions.Go("J", "最速且驱逐至少 3 艘");
                    return RouteDecisions.Go(
                        d >= 3 && f.Has("足柄") && (f.Has("羽黒") || f.Has("神風")) ? "M" : "L",
                        "按史实舰与护卫判定");
                case "7-3/J":
                    {
                        if (big != 0 || !f.Fast || f.DD <= 1)
                            return RouteDecisions.Go("M", "含大型舰、低速舰或驱逐不足");
                        var names = HistoricalNames.Count(name => f.Has(name));
                        if (f.DD == 2)
                        {
                            return RouteDecisions.Go(
                                names == 3 && (f.Heavy < 4 || (f.Has("妙高") && f.Has("高雄")))
                                    ? "P" : "M",
                                "双驱逐与史实舰判定");
                        }
                        return RouteDecisions.Go(names >= 2 || f.Heavy < 3 ? "P" : "M",
                            "按史实舰与重巡系数量判断");
                    }
                case "7-3/M":
                    if (f.CV != 0) return RouteDecisions.Go("N", "含正规空母系");
                    if (f.Has("羽黒") && f.Has("足柄") && f.Has("神風") &&
                        !(f.BB + f.FBB + f.CVL != 0))
                    {
                        return RouteDecisions.Go("P", "史实舰带路");
                    }
                    if (big >= 2 || f.SS >= 4)
                        return RouteDecisions.Go("N", "双大型舰或至少 4 潜艇");
                    return RouteDecisions.Go(f.BB == 1 || f.AO != 0 || f.AV >= 2 ? "O" : "P",
                        "按战舰与辅助舰判断");

                case "7-4/1":
                case "7-4/C":
                case "7-4/E":
                case "7-4/J":
                case "7-4/M":
                    {
                        var taiyo = f.Ships.Count(s =>
                            s != null && s.Name != null &&
                            TaiyoNames.Any(name => s.Name.StartsWith(name, StringComparison.Ordinal)));
                        var training = f.Size == 5 && f.CT == 1 && f.DE >= 3 &&
                            taiyo + f.CT + d == 5;
                        var carriers = f.CVL + (f.Has("あきつ丸") ? 1 : 0);
                        var heavy = f.SS + f.BB + f.FBB + f.CV;
                        var assault = f.LHA != 0 && d >= 3 && f.DE >= 2;
                        var light = (f.BBV + carriers < 3) && f.Heavy < 2 && f.Light < 2 &&
                            (d >= 3 || f.DE >= 2);
                        var escort = f.BBV < 3 && carriers < 3 &&
                            (d >= 4 || (d >= 3 && f.CT != 0) || f.DE >= 3 ||
                             (f.DD >= 2 && f.Plus));

                        if (key == "7-4/1")
                        {
                            return RouteDecisions.Go(
                                heavy == 0 && (assault || light) ? "A" : "C",
                                "按主力舰和反潜护卫编成判断");
                        }
                        if (key == "7-4/C")
                        {
                            return RouteDecisions.Go(
                                heavy == 0 && escort ? "E" : "D",
                                "按航速与反潜护卫编成判断");
                        }
                        if (key == "7-4/E")
                        {
                            return RouteDecisions.Go(
                                f.AO + f.LHA != 0 && f.DE >= 4 &&
                                taiyo + f.AO + f.LHA + d == 6 ? "G" : "J",
                                "按补给舰、扬陆舰与海防编成判断");
                        }
                        if (key == "7-4/J")
                        {
                            var to = training
                                ? "P"
                                : heavy == 0 && (assault || escort || light) ? "L" : "K";
                            if (to == "K") return RouteDecisions.Go("K", "不满足护卫编成条件");
                            return RouteDecisions.Scout(f.Scores, 4, 33, 37, "K", to);
                        }
                        if (training) return RouteDecisions.Go("P", "练巡与海防编成（待验证）");
                        if (f.Scores[3] < 45) return RouteDecisions.Go("N", "索敌 ×4 不足 45");
                        var diversion = f.BB + f.CV != 0 || f.FBB >= 2 || f.BBV >= 2 ||
                            carriers >= 2 || d <= 1;
                        var rest = diversion
                            ? RouteDecisions.Go("O", "主力舰或护卫限制")
                            : f.Scores[3] >= 57
                                ? RouteDecisions.Go("P", "索敌 ×4 达到参考值 57")
                                : RouteDecisions.Unknown("索敌 ×4 未达参考值 57，门槛待验证", "O", "P");
                        return f.Scores[3] < 47
                            ? RouteDecisions.First("N", null, rest, "索敌 ×4 在 45 至不足 47")
                            : rest;
                    }
                case "7-4/G":
                    return RouteDecisions.Unknown("索敌门槛未确定", "I", "L");
                case "7-4/K":
                    return RouteDecisions.Go("M", "目前仅观测到前往 M");

                case "7-5/B":
                    if (f.Plus) return RouteDecisions.Go("D", "高速+ 以上");
                    if (f.CV >= 2 || f.BB >= 2 || f.CL == 0 || d <= 1)
                        return RouteDecisions.Go("C", "重型舰或护卫限制");
                    if (d >= 3) return RouteDecisions.Go("D", "驱逐与海防至少 3 艘");
                    return RouteDecisions.Go(
                        f.CV != 0 || f.CVL >= 2 || f.Battleships >= 3 || f.Heavy >= 3 ? "C" : "D",
                        "按大型舰与重巡系判断");
                case "7-5/D":
                    if (f.Fastest) return RouteDecisions.Go("F", "全队最速");
                    if (f.CV >= 2 || f.CVL >= 3 || large + f.Heavy >= 3 ||
                        (f.CL == 0 && f.DD == 0))
                    {
                        return RouteDecisions.Go("E", "超出轻型编成上限");
                    }
                    if (f.Plus || d >= 3) return RouteDecisions.Go("F", "高速+ 或至少 3 艘护卫");
                    return RouteDecisions.Go(
                        d <= 1 || f.Battleships + f.CVL >= 3 ? "E" : "F",
                        "按护卫与大型舰数量判断");
                case "7-5/I":
                    return RouteDecisions.Scout(f.Scores, 4, 53, 59, "L", "M");
                case "7-5/J":
                    if (f.Plus ||
                        (f.CVL == 1 && f.Heavy == 2 && f.CL == 1 && d == 2))
                    {
                        return RouteDecisions.Go("O", "高速+ 或指定轻母编成");
                    }
                    if (f.CV != 0 || f.CVL >= 3 || f.BB >= 2 ||
                        f.Battleships + f.Heavy >= 3 || d <= 1)
                    {
                        return RouteDecisions.Go("N", "主力舰或护卫限制");
                    }
                    return RouteDecisions.Go(d >= 3 || f.Fast ? "O" : "N",
                        "按护卫与航速判断");
                case "7-5/P":
                    {
                        var viaR = !f.Fastest &&
                            (f.CV != 0 || big >= 2 || f.Battleships + f.Heavy >= 3 || f.CL == 0);
                        return RouteDecisions.Scout(f.Scores, 4, 56, 62, "S", viaR ? "R" : "T");
                    }
            }

            return null;
        }
    }
}
