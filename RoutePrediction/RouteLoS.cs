using System;
using System.Collections.Generic;

namespace Sakuno.KanColle.Amatsukaze.Plugin.RoutePrediction
{
    internal enum RouteLoSClass
    {
        CarrierFighter,
        CarrierDiveBomber,
        CarrierTorpedoBomber,
        CarrierRecon,
        SeaplaneRecon,
        SeaplaneBomber,
        SeaplaneFighter,
        SmallRadar,
        LargeRadar,
        Searchlight,
        LargeSearchlight,
        ASWPatrol,
        Autogyro,
        LargeFlyingBoat,
        CommandFacility,
        AviationPersonnel,
        SurfacePersonnel,
        Sonar,
        LargeSonar,
        SubmarineEquip,
        Torpedo,
        SmallMainGun,
        NightFighter,
        NightTorpedoBomber,
        JetFighterBomber,
        Other,
    }

    /// <summary>
    /// LoS contribution calculation used by the KantaiHomo routing rules
    /// (Formula 33 with the newer equipment categories and HQ-scale rule
    /// correction). The caller supplies each ship's current displayed LoS and
    /// equipment master data; the first-fleet snapshot builder handles ING.
    /// </summary>
    internal static class RouteLoS
    {
        static readonly HashSet<int> NightFighterIDs = new HashSet<int> { 254, 255, 338, 339, 473 };
        static readonly HashSet<int> NightTorpedoBomberIDs = new HashSet<int> { 257, 344, 345, 373, 374, 389, 545 };

        internal static double CalculateEquipmentContribution(
            int masterID,
            int equipType,
            int los,
            int level)
        {
            var category = GetClass(masterID, equipType);
            return GetEquipCoefficient(category) *
                   (los + GetImprovementCoefficient(category) * Math.Sqrt(level));
        }

        internal static double[] CalculateScores(
            double totalBaseLoS,
            double totalEquipmentLoS,
            int shipCount,
            int hqLevel)
        {
            var sizeAdjustment = 2 * (6 - shipCount);
            var hqPenalty = CalculateHQPenalty(hqLevel, 40);
            var scores = new double[4];
            for (var i = 0; i < scores.Length; i++)
            {
                var coefficient = i + 1;
                scores[i] = totalBaseLoS + coefficient * totalEquipmentLoS - hqPenalty + sizeAdjustment;
            }
            return scores;
        }

        internal static double CalculateCorrection(int hqLevel)
        {
            return CalculateHQPenalty(hqLevel, 40) - CalculateHQPenalty(hqLevel, 35) - 6;
        }

        internal static int CalculateHQPenalty(int hqLevel, int coefficientPercent)
        {
            return (int)Math.Ceiling(coefficientPercent * hqLevel / 100.0);
        }

        internal static RouteLoSClass GetClass(int masterID, int equipType)
        {
            if (NightFighterIDs.Contains(masterID))
                return RouteLoSClass.NightFighter;
            if (NightTorpedoBomberIDs.Contains(masterID))
                return RouteLoSClass.NightTorpedoBomber;

            switch (equipType)
            {
                case 6: return RouteLoSClass.CarrierFighter;
                case 45: return RouteLoSClass.SeaplaneFighter;
                case 57: return RouteLoSClass.JetFighterBomber;
                case 7: return RouteLoSClass.CarrierDiveBomber;
                case 8: return RouteLoSClass.CarrierTorpedoBomber;
                case 11: return RouteLoSClass.SeaplaneBomber;
                case 9: return RouteLoSClass.CarrierRecon;
                case 10: return RouteLoSClass.SeaplaneRecon;
                case 94: return RouteLoSClass.CarrierRecon;
                case 12: return RouteLoSClass.SmallRadar;
                case 13: return RouteLoSClass.LargeRadar;
                case 93: return RouteLoSClass.LargeRadar;
                case 29: return RouteLoSClass.Searchlight;
                case 42: return RouteLoSClass.LargeSearchlight;
                case 25: return RouteLoSClass.Autogyro;
                case 26: return RouteLoSClass.ASWPatrol;
                case 41: return RouteLoSClass.LargeFlyingBoat;
                case 14: return RouteLoSClass.Sonar;
                case 40: return RouteLoSClass.LargeSonar;
                case 34: return RouteLoSClass.CommandFacility;
                case 35: return RouteLoSClass.AviationPersonnel;
                case 39: return RouteLoSClass.SurfacePersonnel;
                case 22:
                case 51:
                    return RouteLoSClass.SubmarineEquip;
                case 5:
                case 32:
                    return RouteLoSClass.Torpedo;
                case 1:
                    return RouteLoSClass.SmallMainGun;
                case 49:
                case 59:
                    return RouteLoSClass.CarrierRecon;
                case 58:
                    return RouteLoSClass.CarrierTorpedoBomber;
                case 91:
                    return RouteLoSClass.JetFighterBomber;
                default:
                    return RouteLoSClass.Other;
            }
        }

        static double GetEquipCoefficient(RouteLoSClass category)
        {
            switch (category)
            {
                case RouteLoSClass.CarrierTorpedoBomber:
                case RouteLoSClass.NightTorpedoBomber:
                    return 0.8;
                case RouteLoSClass.CarrierRecon:
                    return 1.0;
                case RouteLoSClass.SeaplaneBomber:
                    return 1.1;
                case RouteLoSClass.SeaplaneRecon:
                    return 1.2;
                default:
                    return 0.6;
            }
        }

        static double GetImprovementCoefficient(RouteLoSClass category)
        {
            switch (category)
            {
                case RouteLoSClass.ASWPatrol:
                    return 1.0;
                case RouteLoSClass.LargeFlyingBoat:
                    return 1.2;
                case RouteLoSClass.SeaplaneBomber:
                    return 1.15;
                case RouteLoSClass.CarrierRecon:
                case RouteLoSClass.SeaplaneRecon:
                    return 1.2;
                case RouteLoSClass.SmallRadar:
                    return 1.25;
                case RouteLoSClass.LargeRadar:
                    return 1.4;
                default:
                    return 0;
            }
        }
    }
}
