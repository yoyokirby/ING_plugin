using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Sakuno.KanColle.Amatsukaze.Plugin.RoutePrediction
{
    internal static class RouteDisplay
    {
        static readonly Dictionary<int, string> TypeNames = new Dictionary<int, string>
        {
            { 0, "起点" }, { 1, "无战斗" }, { 2, "资源点" }, { 3, "漩涡" },
            { 4, "战斗点" }, { 5, "首领战" }, { 6, "运输点" }, { 7, "航空战" },
            { 8, "终点" }, { 9, "航空资源点" }, { 10, "空袭战" }, { 11, "夜战" },
            { 12, "夜转昼战" }, { 13, "远程炮击" }, { 14, "泊地修理" }, { 15, "潜水空袭" },
            { 90, "无战斗" }, { 91, "能动分歧" },
        };

        static readonly Dictionary<int, string> TypeIcons = new Dictionary<int, string>
        {
            { 0, "start_1" }, { 1, "empty" }, { 2, "resource" }, { 3, "vortex" },
            { 4, "battle" }, { 5, "boss" }, { 6, "landing" }, { 7, "air_battle" },
            { 8, "port" }, { 9, "resource" }, { 10, "air_strike" }, { 11, "night" },
            { 12, "night_to_day" }, { 13, "map_main_17" }, { 14, "empty" }, { 15, "map_main_18" },
            { 90, "empty" }, { 91, "empty" },
        };

        static readonly string[] FormationNames =
        {
            "阵型 1", "单纵阵", "复纵阵", "轮形阵", "梯形阵", "单横阵",
            "警戒阵", "阵型 7", "阵型 8", "阵型 9", "阵型 10",
            "第一警戒航行序列", "第二警戒航行序列", "第三警戒航行序列", "第四警戒航行序列",
        };

        internal static string NodeType(int type)
        {
            string name;
            return TypeNames.TryGetValue(type, out name) ? name : "未知节点";
        }

        internal static string NodeIcon(int type, string id)
        {
            var icon = type == 0 && id == "2"
                ? "start_2"
                : TypeIcons.ContainsKey(type) ? TypeIcons[type] : "unknown";
            return "icons/node/" + icon + ".png";
        }

        internal static string Probability(double? probability)
        {
            if (!probability.HasValue)
                return "未知";

            var p = probability.Value;
            if (p > 0 && p < 0.00005)
                return "<0.01%";
            if (p < 1 - 1e-9 && p > 0.99995)
                return ">99.99%";

            var rounded = Math.Floor(p * 10000 + 0.5) / 100.0;
            return rounded.ToString("0.##", CultureInfo.InvariantCulture) + "%";
        }

        internal static string FleetNames(IList<int> ships, IDictionary<string, string> names)
        {
            var labels = new List<string>();
            var i = 0;
            while (i < ships.Count)
            {
                var id = ships[i];
                var count = 1;
                while (i + count < ships.Count && ships[i + count] == id)
                    count++;

                string name;
                if (names == null || !names.TryGetValue(id.ToString(CultureInfo.InvariantCulture), out name))
                    name = "#" + id.ToString(CultureInfo.InvariantCulture);

                labels.Add(count == 1 ? name : name + " ×" + count.ToString(CultureInfo.InvariantCulture));
                i += count;
            }
            return string.Join("、", labels.ToArray());
        }

        internal static string Formation(int formation)
        {
            if (formation >= 0 && formation < FormationNames.Length)
                return FormationNames[formation];
            return "阵型 " + formation.ToString(CultureInfo.InvariantCulture);
        }

        internal static int StageFor(RouteMap map, bool cleared, int gaugeNum)
        {
            if (cleared)
                return map.Breakpoints.Count + 1;

            var phase = Math.Max(1, gaugeNum);
            if (map.ID == "5-6" && phase > 1)
                phase++;
            return Math.Min(map.Breakpoints.Count + 1, phase);
        }

        internal static string[] StageLabels(string mapID, int stageCount)
        {
            if (mapID == "5-6")
                return new[] { "运输", "解谜", "P2", "P3" };
            if (mapID == "7-5")
                return new[] { "P1", "P2", "P3" };

            var labels = new string[stageCount];
            for (var i = 0; i < stageCount; i++)
                labels[i] = "P" + (i + 1).ToString(CultureInfo.InvariantCulture);
            return labels;
        }
    }
}
