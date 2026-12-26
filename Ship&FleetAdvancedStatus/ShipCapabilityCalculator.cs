using System;

namespace Sakuno.KanColle.Amatsukaze.Plugin.ShipAndFleetAdvancedStatus
{
    internal static class ShipCapabilityCalculator
    {
        // Ship types use the same numeric ids as kc-web's SHIP_TYPE.
        const int TypeDE = 1;
        const int TypeDD = 2;
        const int TypeCL = 3;
        const int TypeCLT = 4;
        const int TypeCAV = 6;
        const int TypeCVL = 7;
        const int TypeFBB = 8;
        const int TypeBB = 9;
        const int TypeBBV = 10;
        const int TypeCV = 11;
        const int TypeBBB = 12;
        const int TypeAO2 = 15;
        const int TypeAV = 16;
        const int TypeLHA = 17;
        const int TypeCVB = 18;
        const int TypeCT = 21;
        const int TypeAO = 22;

        const int EquipmentTypeCarrierBasedDiveBomber = 7;
        const int EquipmentTypeCarrierBasedTorpedoBomber = 8;
        const int EquipmentTypeSeaplaneBomber = 11;
        const int EquipmentTypeSonar = 14;
        const int EquipmentTypeDepthCharge = 15;
        const int EquipmentTypeAAGun = 21;
        const int EquipmentTypeAutogyro = 25;
        const int EquipmentTypeASAircraft = 26;
        const int EquipmentTypeLargeSonar = 40;
        const int EquipmentTypeLandBasedAttackAircraft = 47;
        const int EquipmentTypeLargeLandBasedAttackAircraft = 53;
        const int EquipmentTypeJetFighterBomber = 57;

        const int EquipmentIDHunshinKai2 = 274;

        internal static ShipCapabilityResult Calculate(CapabilityShip ship)
        {
            var result = new ShipCapabilityResult();
            if (ship == null)
                return result;

            result.CanOpeningAsw = GetOpeningAsw(ship);
            result.AntiAirCutInIds = AntiAirCutInDetector.GetAvailableIds(ship);
            result.RocketBarrageRate = GetRocketBarrageRate(ship);
            return result;
        }

        internal static bool GetOpeningAsw(CapabilityShip ship)
        {
            if (ship == null || ship.ID == 0)
                return false;

            var displayAsw = ship.DisplayASW;
            var itemAsw = 0;
            var hasSonar = false;
            var hasAttacker = false;
            var hasAttackerAsw1 = false;
            var hasAnyAswPlane = false;
            var hasAswPlane = false;      // ASW plane in a slot with a non-zero filled capacity
            var hasEmptyAswPlane = false; // ASW plane in a slot with capacity 0 (including the extra slot)
            var hasHighAswTorpedoBomber = false;
            var hasAttackerWithCapacity = false;

            if (ship.Slots != null)
            {
                foreach (var slot in ship.Slots)
                {
                    if (slot == null || slot.Equipment == null || slot.Equipment.ID <= 0)
                        continue;

                    var item = slot.Equipment;
                    itemAsw += item.ASW;

                    if (item.Type == EquipmentTypeSonar || item.Type == EquipmentTypeLargeSonar)
                        hasSonar = true;

                    var isAswPlane = IsAswPlane(item);
                    if (isAswPlane)
                    {
                        hasAnyAswPlane = true;
                        if (slot.FullSlot > 0)
                            hasAswPlane = true;
                        else
                            hasEmptyAswPlane = true;
                    }

                    if (IsAttacker(item))
                    {
                        hasAttacker = true;
                        if (item.ASW >= 1)
                            hasAttackerAsw1 = true;
                        if (item.ASW > 0 && slot.FullSlot > 0)
                            hasAttackerWithCapacity = true;
                    }

                    if (item.Type == EquipmentTypeCarrierBasedTorpedoBomber && item.ASW >= 7)
                        hasHighAswTorpedoBomber = true;
                }
            }

            // Unconditional opening ASW. kc-web uses the master minimum ASW for this.
            if (ship.MinAsw >= 50 && !IsCV(ship.Type) && !IsBB(ship.Type))
                return true;

            if (ship.Type == TypeDE)
            {
                if (displayAsw >= 75 && itemAsw >= 4)
                    return true;
                if (displayAsw >= 60 && hasSonar)
                    return true;
            }

            if (ship.ID == 717)
            {
                // 山汐丸改
                if (hasAttacker)
                {
                    if (hasSonar && (hasAttackerAsw1 || hasAnyAswPlane))
                    {
                        if (displayAsw >= 100)
                            return true;
                    }
                }
                else if (hasSonar)
                {
                    if (displayAsw >= 100)
                        return true;
                }
            }
            else if (ship.Type == TypeDD || ship.Type == TypeCL || ship.Type == TypeCLT ||
                     ship.Type == TypeCT || ship.Type == TypeAO || ship.Type == TypeAO2)
            {
                if (hasSonar && displayAsw >= 100)
                    return true;
            }

            if ((ship.Type2 == 76 && !string.IsNullOrEmpty(ship.Name) && ship.Name.IndexOf('改') >= 0) ||
                ship.ID == 646)
            {
                // 大鷹型改 / 加賀改二護
                return hasAnyAswPlane || hasAttackerAsw1;
            }

            if (ship.Type == TypeCVL)
            {
                if (ship.ID == 508 || ship.ID == 509)
                    return false;

                if (hasSonar && (hasAswPlane || hasAttackerAsw1))
                {
                    if (displayAsw >= 100)
                        return true;
                }

                var lowAswRoute = hasAswPlane ||
                                  hasHighAswTorpedoBomber ||
                                  (hasEmptyAswPlane && hasAttackerWithCapacity);

                if (lowAswRoute && displayAsw >= 65)
                    return true;

                if (hasSonar && lowAswRoute && displayAsw >= 50)
                    return true;
            }

            if (ship.ID == 554)
            {
                // 日向改二
                foreach (var slot in ship.Slots)
                {
                    if (slot == null || slot.Equipment == null)
                        continue;
                    if (slot.Equipment.ID == 326 || slot.Equipment.ID == 327)
                        return true;
                }

                var count = 0;
                foreach (var slot in ship.Slots)
                {
                    if (slot == null || slot.Equipment == null)
                        continue;
                    var id = slot.Equipment.ID;
                    if (id == 69 || id == 324 || id == 325)
                        count++;
                }
                return count >= 2;
            }

            if (ship.ID == 411 || ship.ID == 412)
            {
                // 扶桑型改二
                if (hasSonar && displayAsw >= 100)
                {
                    foreach (var slot in ship.Slots)
                    {
                        if (slot == null || slot.Equipment == null)
                            continue;
                        var item = slot.Equipment;
                        if (item.Type == EquipmentTypeSeaplaneBomber ||
                            item.Type == EquipmentTypeDepthCharge ||
                            IsAswPlane(item))
                            return true;
                    }
                }
            }

            if (ship.Type == TypeBBV || ship.Type == TypeLHA)
            {
                if (hasSonar && displayAsw >= 100 && (hasAttackerAsw1 || hasAnyAswPlane))
                    return true;
            }

            return false;
        }

        internal static double GetRocketBarrageRate(CapabilityShip ship)
        {
            if (ship == null)
                return 0;

            var hunshinCount = 0;
            double sumAntiAirWeight = 0;

            if (ship.Slots != null)
            {
                foreach (var slot in ship.Slots)
                {
                    if (slot == null || slot.Equipment == null || slot.Equipment.ID <= 0)
                        continue;

                    var item = slot.Equipment;
                    if (item.ID == EquipmentIDHunshinKai2)
                        hunshinCount++;

                    sumAntiAirWeight += GetAntiAirWeight(item);
                }
            }

            if (hunshinCount == 0 || !IsRocketBarrageShipType(ship.Type))
                return 0;

            // Same formula as kc-web Ship.getHunshinRate.
            var antiAirWeight = ship.BaseAA + 2 * sumAntiAirWeight;
            var rate = (0.9 * Math.Min(ship.Luck, 50) + Math.Floor(antiAirWeight)) / 281.0;

            if (hunshinCount == 2)
                rate += 0.15;
            else if (hunshinCount >= 3)
                rate += 0.3;

            if (ship.Type2 == 2)
                rate += 0.25;

            return 100 * rate;
        }

        static bool IsCV(int type)
        {
            return type == TypeCV || type == TypeCVL || type == TypeCVB;
        }

        static bool IsBB(int type)
        {
            return type == TypeFBB || type == TypeBB || type == TypeBBB || type == TypeBBV;
        }

        static bool IsRocketBarrageShipType(int type)
        {
            return type == TypeCAV || type == TypeCVL || type == TypeBBV ||
                   type == TypeCV || type == TypeAV || type == TypeCVB;
        }

        static bool IsAswPlane(CapabilityEquipment item)
        {
            return item.Type == EquipmentTypeAutogyro || item.Type == EquipmentTypeASAircraft;
        }

        static bool IsAttacker(CapabilityEquipment item)
        {
            if (item.Type == EquipmentTypeCarrierBasedDiveBomber ||
                item.Type == EquipmentTypeCarrierBasedTorpedoBomber ||
                item.Type == EquipmentTypeSeaplaneBomber ||
                item.Type == EquipmentTypeLandBasedAttackAircraft ||
                item.Type == EquipmentTypeLargeLandBasedAttackAircraft ||
                item.Type == EquipmentTypeJetFighterBomber)
                return true;

            // kc-web's isAswBomber1: ASW patrol aircraft (not autogyro) with bomber >= 4.
            return item.Type == EquipmentTypeASAircraft && item.DiveBomberAttack >= 4;
        }

        static double GetAntiAirWeight(CapabilityEquipment item)
        {
            double total = 0;

            if (item.Icon == 16)
                total = item.AntiAir * 2;
            else if (item.Type == 36)
                total = item.AntiAir * 2;
            else if (item.Type == EquipmentTypeAAGun)
                total = item.AntiAir * 3;
            else if (item.Type == 12)
                total = item.AntiAir * 1.5;
            else if (item.Type == 13)
                total = item.AntiAir * 1.8;

            if ((item.Icon == 16 || item.Type == 36) && item.AntiAir <= 7)
                total += 1 * Math.Sqrt(item.Remodel);
            else if ((item.Icon == 16 || item.Type == 36) && item.AntiAir > 7)
                total += 1.5 * Math.Sqrt(item.Remodel);
            else if (item.Type == EquipmentTypeAAGun && item.AntiAir <= 7)
                total += 2 * Math.Sqrt(item.Remodel);
            else if (item.Type == EquipmentTypeAAGun && item.AntiAir > 7)
                total += 3 * Math.Sqrt(item.Remodel);

            return total;
        }
    }
}
