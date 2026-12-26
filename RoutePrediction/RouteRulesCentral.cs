namespace Sakuno.KanColle.Amatsukaze.Plugin.RoutePrediction
{
    internal static class RouteRulesCentral
    {
        internal static RouteDecision Decide(string key, RouteFleet f)
        {
            var big = f.Capital;
            var light = f.CL + f.DD;
            var pair = f.Has("長門改二") && f.Has("陸奥改二");
            switch (key)
            {
                case "6-1/1":
                    if (big + f.Heavy >= 3 || f.Battleships >= 2)
                        return RouteDecisions.Go("B", "大型舰或重巡系过多");
                    if (f.SS >= 3 &&
                        (f.SS == f.Size || (f.AS == 1 && f.SS + 1 == f.Size)))
                    {
                        return RouteDecisions.Go("A", "潜艇主力编成");
                    }
                    if (f.AS == 1 &&
                        ((f.SS == 3 && f.DD == 2) || (f.SS == 4 && light == 1)))
                    {
                        return RouteDecisions.Go("A", "潜水母舰护卫编成");
                    }
                    return RouteDecisions.Go(light != 0 ? "C" : "B", "按有无轻巡与驱逐判断");
                case "6-1/A":
                    return RouteDecisions.Go(f.AS != 0 ? "F" : "D",
                        f.AS != 0 ? "含潜水母舰" : "无潜水母舰");
                case "6-1/G":
                    {
                        if (f.SS <= 2 || big + f.Heavy >= 2)
                            return RouteDecisions.Go("I", "潜艇不足或重型舰过多");
                        var rest = RouteDecisions.Scout(f.Scores, 4, 12, 16, "I", "H");
                        return f.AS != 0
                            ? rest
                            : RouteDecisions.First("I", 15, rest, "无潜水母舰");
                    }
                case "6-1/H":
                    if (f.AS != 0)
                        return RouteDecisions.Scout(f.Scores, 4, 20, 25, "E", "K");
                    if (f.Scores[3] < 20) return RouteDecisions.Go("E", "索敌 ×4 不足 20");
                    if (f.Scores[3] < 25)
                    {
                        return RouteDecisions.Unknown(
                            "无潜水母舰，索敌 ×4 在 20 至不足 25", "E", "J", "K");
                    }
                    return RouteDecisions.Scout(f.Scores, 4, 25, 36, "J", "K");

                case "6-2/1":
                    if (light >= 4) return RouteDecisions.Go("B", "轻巡与驱逐至少 4 艘");
                    if (f.BBV + f.CAV + f.AV + f.LHA >= 2)
                        return RouteDecisions.Go("C", "航空舰或扬陆舰带路");
                    if (big >= 5) return RouteDecisions.Go("B", "大型舰至少 5 艘");
                    return big == 4
                        ? RouteDecisions.Split("B", 65, "C", "大型舰 4 艘")
                        : RouteDecisions.Go("C", "大型舰不超过 3 艘");
                case "6-2/B":
                    if (light >= 5) return RouteDecisions.Go("D", "轻巡与驱逐至少 5 艘");
                    return f.Carriers >= 3 || f.Battleships != 0
                        ? RouteDecisions.Go("C", "含战舰系或至少 3 艘空母系")
                        : RouteDecisions.Split("C", 70, "D", "其余编成");
                case "6-2/C":
                    if (big >= 5 || big + f.Heavy == 6 || big + f.SS == 6)
                        return RouteDecisions.Go("A", "大型舰与重巡系或潜艇过多");
                    return RouteDecisions.Go(big >= 3 ? "D" : "E", "大型舰 " + big + " 艘");
                case "6-2/D":
                    return RouteDecisions.Go(
                        big != 0 || f.DD <= 2 || light <= 4 ? "F" : "H",
                        "按大型舰、驱逐与轻巡判断");
                case "6-2/E":
                    if (f.DD <= 1 || f.Battleships >= 2 || f.Carriers >= 2)
                        return RouteDecisions.Go("F", "驱逐不足或大型舰过多");
                    return RouteDecisions.Scout(f.Scores, 3, 43, 50, "I", "J");
                case "6-2/H":
                    return RouteDecisions.Unknown("索敌 ×3 门槛未确定", "G", "K");
                case "6-2/I":
                    return f.SS >= 4
                        ? RouteDecisions.Go("G", "潜艇至少 4 艘")
                        : RouteDecisions.Scout(f.Adjusted, 3, 35, 40, "G", "K");

                case "6-3/E":
                    if (f.CL >= 3 || f.AV >= 2)
                        return RouteDecisions.Go("F", "轻巡至少 3 艘或双水母");
                    return f.CL <= 1 && f.DD >= 3
                        ? RouteDecisions.Go("G", "驱逐至少 3 艘且轻巡至多 1 艘")
                        : RouteDecisions.Split("F", 60, "G", "其余编成");
                case "6-3/H":
                    return RouteDecisions.Scout(f.Adjusted, 3, 36, 38, "I", "J");

                case "6-4/":
                    if (f.LHA != 0 || f.Carriers != 0 || f.CAV >= 3 || f.DD <= 1 ||
                        (f.Battleships >= 2 && !pair))
                    {
                        return RouteDecisions.Go("2", "右侧出发");
                    }
                    return RouteDecisions.Go("1", "左侧出发");
                case "6-4/1":
                    return RouteDecisions.Go(
                        f.Fast && ((f.FlagshipCL && f.DD >= 3) || f.DD >= 4) ? "B" : "A",
                        "按航速、旗舰与驱逐数量判断");
                case "6-4/A":
                    if (f.Has("秋津洲"))
                    {
                        return RouteDecisions.Go(
                            f.CAV == 1 || f.CL != 0 || f.DD >= 3 ? "D" : "E", "秋津洲带路");
                    }
                    if (f.Battleships != 0 || !f.Fast) return RouteDecisions.Go("E", "含战舰系或低速舰");
                    return RouteDecisions.Go(f.FlagshipCL || f.DD >= 3 ? "D" : "E",
                        "按旗舰和驱逐数量判断");
                case "6-4/E":
                    if (f.Has("秋津洲") || f.Has("如月"))
                        return RouteDecisions.Go("D", "秋津洲或如月带路");
                    return RouteDecisions.Go(
                        !f.Fast || f.CAV == 2 || f.CA >= 2 || f.CL == 0 ? "G" : "D",
                        "按航速和巡洋舰判断");
                case "6-4/J":
                    if (f.CL == 0 || f.DD <= 1 || (big >= 3 && !pair))
                        return RouteDecisions.Go("L", "轻型护卫不足或大型舰过多");
                    if (f.LHA != 0) return RouteDecisions.Go("N", "含扬陆舰");
                    return RouteDecisions.Go(f.Carriers <= 1 || f.Fast ? "I" : "L",
                        "按空母系与航速判断");
                case "6-4/K":
                    return RouteDecisions.Go(
                        f.Battleships >= 2 || f.Battleships + f.Heavy >= 3 || f.DD <= 1 ? "H" : "J",
                        "按主力舰与驱逐判断");

                case "6-5/":
                    return RouteDecisions.Go(
                        f.Carriers != 0 || f.CLT != 0 || f.Battleships >= 4 || f.CL == 0 ? "1" : "2",
                        "按空母系、雷巡、战舰与轻巡选起点");
                case "6-5/B":
                    return RouteDecisions.Go(f.Battleships >= 3 || f.DD <= 1 ? "C" : "F",
                        "按战舰系与驱逐数量判断");
                case "6-5/C":
                    return RouteDecisions.Go(
                        f.DD == 0 || big >= 4 || big + f.Heavy >= 5 || f.CLT >= 2 ? "E" : "D",
                        "按大型舰及护卫判断");
                case "6-5/E":
                    return RouteDecisions.Go(
                        f.DD != 0 && f.CL != 0 && f.Carriers != 0 ? "H" : "I",
                        "按有无驱逐、轻巡与空母系判断");
                case "6-5/G":
                    return RouteDecisions.Scout(f.Scores, 3, 50, 50, "K", "M");
                case "6-5/I":
                    if (f.CL == 0) return RouteDecisions.Go("H", "无轻巡");
                    if (f.DD >= 2) return RouteDecisions.Go("J", "驱逐至少 2 艘");
                    return RouteDecisions.Go(
                        f.Battleships != 0 || f.Carriers >= 3 || f.Carriers + f.Heavy >= 5 ? "H" : "J",
                        "按大型舰与重巡系判断");
                case "6-5/J":
                    return RouteDecisions.Scout(f.Scores, 3, 35, 35, "L", "M");
            }

            return null;
        }
    }
}
