using System;

namespace Sakuno.KanColle.Amatsukaze.Plugin.ShipAndFleetAdvancedStatus
{
    /// <summary>
    /// Returns the range shown by the game. ING's api_leng (Ship.Range)
    /// includes the visible equipment range, but the current game also has
    /// hidden item-bonus range extensions. These port the seven "range"
    /// entries in kc-web's bonusData:
    /// - Type 2 Recon (item 61) on Ise/Hyuuga Kai Ni and Hiryuu/Souryuu Kai Ni/Kai San.
    /// - SG Radar (early 315 / late 456) on USN destroyer classes
    ///   (type2 87/91), Dan Yang, Yukikaze Kai Ni and Fubuki Kai San Go (Type 6).
    /// </summary>
    internal static class ShipRangeCalculator
    {
        const int Type2ReconID = 61;
        const int SgRadarEarlyID = 315;
        const int SgRadarLateID = 456;

        internal static int Calculate(CapabilityShip ship)
        {
            if (ship == null)
                return 0;

            // ING's api_leng is the range before kc-web's hidden bonus.
            var range = Math.Max(ship.Range, 1);

            var hasType2Recon = false;
            var hasSgRadarEarly = false;
            var hasSgRadarLate = false;

            if (ship.Slots != null)
            {
                foreach (var slot in ship.Slots)
                {
                    if (slot == null || slot.Equipment == null)
                        continue;

                    switch (slot.Equipment.ID)
                    {
                        case Type2ReconID:
                            hasType2Recon = true;
                            break;
                        case SgRadarEarlyID:
                            hasSgRadarEarly = true;
                            break;
                        case SgRadarLateID:
                            hasSgRadarLate = true;
                            break;
                    }
                }
            }

            if (hasType2Recon && IsType2ReconBonusShip(ship.ID))
                range += 1;

            if (IsSgRadarBonusShip(ship))
            {
                if (hasSgRadarEarly)
                    range += 1;
                if (hasSgRadarLate)
                    range += 1;
            }

            return range;
        }

        static bool IsType2ReconBonusShip(int shipID)
        {
            switch (shipID)
            {
                case 553: // 伊勢改二
                case 554: // 日向改二
                case 196: // 飛龍改二
                case 197: // 蒼龍改二
                case 1031: // 飛龍改三
                    return true;
                default:
                    return false;
            }
        }

        static bool IsSgRadarBonusShip(CapabilityShip ship)
        {
            if (ship.ID == 651 || ship.ID == 656 || ship.ID == 1040)
                return true;

            return ship.Type2 == 87 || ship.Type2 == 91;
        }
    }
}
