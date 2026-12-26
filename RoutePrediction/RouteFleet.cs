using System;
using System.Collections.Generic;

namespace Sakuno.KanColle.Amatsukaze.Plugin.RoutePrediction
{
    internal sealed class RouteEquipment
    {
        internal int ID;
        internal int Type;
    }

    internal sealed class RouteShip
    {
        internal string Name;
        internal int Type;
        internal int Speed;
        internal List<RouteEquipment> Equipment = new List<RouteEquipment>();
    }

    /// <summary>
    /// A snapshot of the first fleet for routing. The type/count properties
    /// mirror KantaiHomo's RouteFleet and the naval abbreviations used by the
    /// routing rules.
    /// </summary>
    internal sealed class RouteFleet
    {
        static readonly int[] LandingCraftIDs = { 68, 166, 167, 193, 409, 436, 449, 525, 526 };

        internal readonly IList<RouteShip> Ships;
        internal readonly int Size;
        internal readonly int Speed;
        internal readonly int Radar;
        internal readonly int Drums;
        internal readonly int Landing;
        internal readonly double[] Scores;
        internal readonly double[] Adjusted;

        readonly int[] _counts = new int[24];

        internal RouteFleet(IList<RouteShip> ships, double[] scores, double correction)
        {
            Ships = ships ?? new List<RouteShip>();
            Scores = scores ?? new double[4];
            Adjusted = new double[Scores.Length];
            for (var i = 0; i < Scores.Length; i++)
                Adjusted[i] = Scores[i] + correction;

            Size = Ships.Count;

            var speed = 0;
            for (var i = 0; i < Ships.Count; i++)
            {
                var ship = Ships[i];
                if (ship == null)
                    continue;

                if (i == 0 || ship.Speed < speed)
                    speed = ship.Speed;

                if (ship.Type >= 0 && ship.Type < _counts.Length)
                    _counts[ship.Type]++;

                if (HasRadar(ship))
                    Radar++;
                if (HasDrum(ship))
                    Drums++;
                if (HasLandingCraft(ship))
                    Landing++;
            }
            Speed = speed;
        }

        internal RouteFleet(IList<RouteShip> ships, double[] scores)
            : this(ships, scores, 0)
        {
        }

        static bool HasRadar(RouteShip ship)
        {
            if (ship.Equipment == null)
                return false;

            for (var i = 0; i < ship.Equipment.Count; i++)
            {
                var equipment = ship.Equipment[i];
                if (equipment != null && (equipment.Type == 12 || equipment.Type == 13))
                    return true;
            }
            return false;
        }

        static bool HasDrum(RouteShip ship)
        {
            if (ship.Equipment == null)
                return false;

            for (var i = 0; i < ship.Equipment.Count; i++)
            {
                var equipment = ship.Equipment[i];
                if (equipment != null && equipment.ID == 75)
                    return true;
            }
            return false;
        }

        static bool HasLandingCraft(RouteShip ship)
        {
            if (ship.Equipment == null)
                return false;

            for (var i = 0; i < ship.Equipment.Count; i++)
            {
                var equipment = ship.Equipment[i];
                if (equipment == null)
                    continue;

                for (var j = 0; j < LandingCraftIDs.Length; j++)
                {
                    if (LandingCraftIDs[j] == equipment.ID)
                        return true;
                }
            }
            return false;
        }

        internal bool Has(string name)
        {
            for (var i = 0; i < Ships.Count; i++)
            {
                var ship = Ships[i];
                if (ship != null && ship.Name != null &&
                    ship.Name.StartsWith(name, StringComparison.Ordinal))
                {
                    return true;
                }
            }
            return false;
        }

        internal bool Fast { get { return Speed >= 10; } }
        internal bool Plus { get { return Speed >= 15; } }
        internal bool Fastest { get { return Speed >= 20; } }
        internal bool FlagshipCL
        {
            get { return Ships.Count > 0 && Ships[0] != null && Ships[0].Type == 3; }
        }

        internal int DE { get { return Count(1); } }
        internal int DD { get { return Count(2); } }
        internal int CL { get { return Count(3); } }
        internal int CT { get { return Count(21); } }
        internal int CLT { get { return Count(4); } }
        internal int CA { get { return Count(5); } }
        internal int CAV { get { return Count(6); } }
        internal int BB { get { return Count(9) + Count(12); } }
        internal int FBB { get { return Count(8); } }
        internal int BBV { get { return Count(10); } }
        internal int CV { get { return Count(11) + Count(18); } }
        internal int CVL { get { return Count(7); } }
        internal int SS { get { return Count(13) + Count(14); } }
        internal int AV { get { return Count(16); } }
        internal int AO { get { return Count(22); } }
        internal int AS { get { return Count(20); } }
        internal int LHA { get { return Count(17); } }
        internal int AR { get { return Count(19); } }

        internal int Escorts { get { return DD + DE; } }
        internal int Light { get { return CL + CLT + CT; } }
        internal int Heavy { get { return CA + CAV; } }
        internal int Battleships { get { return BB + FBB + BBV; } }
        internal int Carriers { get { return CV + CVL; } }
        internal int Capital { get { return Battleships + Carriers; } }

        int Count(int type)
        {
            return type >= 0 && type < _counts.Length ? _counts[type] : 0;
        }
    }
}
