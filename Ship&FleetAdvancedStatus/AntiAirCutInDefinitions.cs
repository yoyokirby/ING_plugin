using System.Collections.Generic;

namespace Sakuno.KanColle.Amatsukaze.Plugin.ShipAndFleetAdvancedStatus
{
    /// <summary>
    /// Port of kc-web's Const.ANTI_AIR_CUTIN table and
    /// ANTI_AIR_CUT_IN_PRIORITIES list.
    /// Source: src/classes/constants/battle.ts at the revision recorded in
    /// ALGORITHM_NOTES.md.
    /// </summary>
    internal sealed class AntiAirCutInDefinition
    {
        internal int ID { get; set; }
        internal double RateCorr { get; set; }
        internal int FixCorrA { get; set; }
        internal int FixCorrB { get; set; }
        internal int RatePercent { get; set; }
        internal int PriorityIndex { get; set; }

        internal int Fixed
        {
            get { return FixCorrA + FixCorrB; }
        }
    }

    internal static class AntiAirCutInDefinitions
    {
        static readonly int[] Priorities =
        {
            38, 39, 40, 42, 41, 10, 43, 46, 11, 25, 48, 1, 34, 44, 26, 4, 2, 35, 36,
            27, 45, 50, 49, 51, 52, 19, 21, 29, 53, 16, 14, 3, 5, 6, 28, 37, 33, 30,
            8, 13, 15, 7, 20, 24, 32, 12, 31, 47, 17, 18, 22, 9, 23,
        };

        static readonly Dictionary<int, AntiAirCutInDefinition> ById =
            new Dictionary<int, AntiAirCutInDefinition>();
        static readonly List<AntiAirCutInDefinition> AllList = new List<AntiAirCutInDefinition>();

        static AntiAirCutInDefinitions()
        {
            Add(0, 1.0, 1, 0, 100);
            Add(1, 1.7, 3, 5, 65);
            Add(2, 1.7, 3, 4, 55);
            Add(3, 1.6, 2, 3, 50);
            Add(4, 1.5, 5, 2, 52);
            Add(5, 1.5, 2, 3, 50);
            Add(6, 1.45, 4, 1, 40);
            Add(7, 1.35, 2, 2, 45);
            Add(8, 1.4, 2, 3, 50);
            Add(9, 1.3, 1, 2, 40);
            Add(10, 1.65, 3, 6, 60);
            Add(11, 1.5, 2, 5, 55);
            Add(12, 1.25, 1, 3, 45);
            Add(13, 1.35, 1, 4, 35);
            Add(14, 1.45, 4, 1, 63);
            Add(15, 1.3, 3, 1, 54);
            Add(16, 1.4, 4, 1, 62);
            Add(17, 1.25, 2, 1, 57);
            Add(18, 1.2, 2, 1, 59);
            Add(19, 1.45, 5, 1, 60);
            Add(20, 1.25, 3, 1, 65);
            Add(21, 1.45, 5, 1, 60);
            Add(22, 1.2, 2, 1, 65);
            Add(23, 1.05, 1, 1, 80);
            Add(24, 1.25, 3, 1, 62);
            Add(25, 1.55, 7, 1, 60);
            Add(26, 1.4, 6, 1, 60);
            Add(27, 1.55, 6, 1, 55);
            Add(28, 1.4, 4, 1, 56);
            Add(29, 1.55, 5, 1, 60);
            Add(30, 1.3, 3, 1, 50);
            Add(31, 1.25, 2, 1, 50);
            Add(32, 1.2, 3, 1, 60);
            Add(33, 1.35, 3, 1, 42);
            Add(34, 1.6, 7, 1, 56);
            Add(35, 1.55, 6, 1, 55);
            Add(36, 1.55, 6, 1, 50);
            Add(37, 1.45, 2, 3, 44);
            Add(38, 1.85, 6, 5, 60);
            Add(39, 1.7, 6, 5, 60);
            Add(40, 1.7, 6, 5, 60);
            Add(41, 1.65, 5, 5, 60);
            Add(42, 1.7, 10, 1, 65);
            Add(43, 1.6, 8, 1, 60);
            Add(44, 1.6, 6, 1, 55);
            Add(45, 1.55, 6, 1, 50);
            Add(46, 1.55, 8, 1, 50);
            Add(47, 1.3, 2, 1, 70);
            Add(48, 1.75, 8, 1, 65);
            Add(49, 1.5, 6, 1, 50);
            Add(50, 1.5, 7, 1, 50);
            Add(51, 1.4, 5, 1, 50);
            Add(52, 1.4, 5, 1, 50);
            Add(53, 1.6, 4, 1, 60);

            for (var i = 0; i < Priorities.Length; i++)
            {
                AntiAirCutInDefinition definition;
                if (ById.TryGetValue(Priorities[i], out definition))
                    definition.PriorityIndex = i;
            }
        }

        static void Add(int id, double rateCorr, int fixCorrA, int fixCorrB, int ratePercent)
        {
            var definition = new AntiAirCutInDefinition
            {
                ID = id,
                RateCorr = rateCorr,
                FixCorrA = fixCorrA,
                FixCorrB = fixCorrB,
                RatePercent = ratePercent,
                PriorityIndex = 99,
            };
            ById.Add(id, definition);
            AllList.Add(definition);
        }

        internal static bool TryGet(int id, out AntiAirCutInDefinition definition)
        {
            return ById.TryGetValue(id, out definition);
        }

        internal static IList<AntiAirCutInDefinition> All
        {
            get { return AllList; }
        }

        internal static int GetPriorityIndex(int id)
        {
            AntiAirCutInDefinition definition;
            if (ById.TryGetValue(id, out definition))
                return definition.PriorityIndex;
            return 99;
        }

        internal static string FormatType(int id)
        {
            if (id == 0)
                return "未发动";
            return id + "种";
        }
    }
}
