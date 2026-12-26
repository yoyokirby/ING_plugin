using System;
using System.Collections.Generic;

namespace Sakuno.KanColle.Amatsukaze.Plugin.ShipAndFleetAdvancedStatus
{
    /// <summary>
    /// Fleet-level ports of kc-web's contact, night contact, smoke, transport
    /// power, and fleet anti-air cut-in calculations.
    /// </summary>
    internal static class FleetInfoCalculator
    {
        // kc-web src/classes/constants/items.ts
        static readonly int[] ReconTypes = { 9, 10, 41, 49 };
        static readonly int[] ContactSelectTypes = { 8, 9, 10, 41, 49 };

        // kc-web src/classes/constants/enums.ts
        const int TypeDD = 2;
        const int TypeCL = 3;
        const int TypeCAV = 6;
        const int TypeBBV = 10;
        const int TypeSSV = 14;
        const int TypeAO2 = 15;
        const int TypeAV = 16;
        const int TypeLHA = 17;
        const int TypeAS = 20;
        const int TypeCT = 21;
        const int TypeAO = 22;

        const int EquipmentTypeLandingCraft = 24;
        const int EquipmentTypeSupplyTransportContainer = 30;
        const int EquipmentTypeCombatRation = 43;
        const int EquipmentTypeSpecialAmphibiousLandingCraft = 46;

        const int EquipmentIDSmoke = 500;
        const int EquipmentIDSmokeKai = 501;
        const int ShipIDKinuKai2 = 487;
        const int NightScoutIconType = 50;

        internal static IList<FleetContactRate> CalculateContactRates(IList<CapabilityShip> ships)
        {
            var contact120 = CreateStateLists();
            var contact117 = CreateStateLists();
            var contact112 = CreateStateLists();
            var sumContactValue = 0.0;

            if (ships != null)
            {
                foreach (var ship in ships)
                {
                    if (ship == null || ship.Slots == null)
                        continue;

                    foreach (var slot in ship.Slots)
                    {
                        if (slot == null || slot.Equipment == null || slot.Equipment.ID <= 0)
                            continue;
                        if (!slot.Equipment.IsPlane || slot.FullSlot <= 0)
                            continue;

                        var item = slot.Equipment;
                        if (IsOneOf(item.Type, ReconTypes))
                            sumContactValue += Math.Floor(item.Scout * Math.Sqrt(slot.FullSlot));

                        if (!IsOneOf(item.Type, ContactSelectTypes))
                            continue;

                        var rates = GetContactSelectRates(item);
                        List<double>[] target;
                        if (item.Accuracy >= 3)
                            target = contact120;
                        else if (item.Accuracy == 2)
                            target = contact117;
                        else
                            target = contact112;

                        for (var state = 0; state < 3; state++)
                            target[state].Add(rates[state]);
                    }
                }
            }

            // kc-web Item.getContactRates(): contact start rate uses
            // int(sum(scout * sqrt(maxSlot)) + 1) / [25, 40, 55].
            var a = Math.Floor(sumContactValue) + 1;
            var startRates = new[]
            {
                Math.Min(a / 25.0, 1.0),
                Math.Min(a / 40.0, 1.0),
                Math.Min(a / 55.0, 1.0),
            };

            var results = new List<FleetContactRate>();
            for (var state = 0; state < 3; state++)
            {
                var remaining = startRates[state];

                var rate120 = remaining * GetAnySelectionRate(contact120[state]);
                remaining -= rate120;

                var rate117 = remaining * GetAnySelectionRate(contact117[state]);
                remaining -= rate117;

                var rate112 = remaining * GetAnySelectionRate(contact112[state]);

                var total = rate120 + rate117 + rate112;
                results.Add(new FleetContactRate
                {
                    AirState = state,
                    StartRatePercent = 100 * startRates[state],
                    Contact120Percent = 100 * rate120,
                    Contact117Percent = 100 * rate117,
                    Contact112Percent = 100 * rate112,
                    TotalRatePercent = Math.Min(100 * total, 100),
                });
            }

            return results;
        }

        internal static FleetNightContactResult CalculateNightContactRate(IList<CapabilityShip> ships)
        {
            var result = new FleetNightContactResult();
            var fleetFailureRate = 1.0;

            if (ships != null)
            {
                foreach (var ship in ships)
                {
                    if (ship == null)
                        continue;

                    var shipFailureRate = 1.0;
                    var shipHasNightScout = false;
                    if (ship.Slots != null)
                    {
                        foreach (var slot in ship.Slots)
                        {
                            if (slot == null || slot.Equipment == null || slot.Equipment.ID <= 0)
                                continue;
                            if (slot.FullSlot <= 0 || slot.Equipment.Icon != NightScoutIconType)
                                continue;

                            result.HasNightScout = true;
                            shipHasNightScout = true;

                            // kc-web Ship constructor: (int(sqrt(scout) * sqrt(level))) / 25.
                            var perPlaneRate = Math.Min(
                                Math.Floor(Math.Sqrt(slot.Equipment.Scout) * Math.Sqrt(ship.Level)) / 25.0,
                                1.0);
                            shipFailureRate -= shipFailureRate * perPlaneRate;
                        }
                    }

                    var shipRate = 1 - shipFailureRate;
                    if (shipHasNightScout)
                    {
                        result.ShipRates.Add(new FleetNightContactShipRate
                        {
                            ShipID = ship.ID,
                            ShipName = string.IsNullOrEmpty(ship.DisplayName) ? ship.Name : ship.DisplayName,
                            RatePercent = 100 * shipRate,
                        });
                    }
                    fleetFailureRate -= fleetFailureRate * shipRate;
                }
            }

            if (!result.HasNightScout)
                return result;

            result.RatePercent = 100 * (1 - fleetFailureRate);
            return result;
        }

        internal static FleetSmokeResult CalculateSmoke(IList<CapabilityShip> ships)
        {
            var result = new FleetSmokeResult();
            if (ships == null || ships.Count == 0)
                return result;

            var n = 0;
            var totalSmokeRemodel = 0.0;
            var totalSmokeKaiRemodel = 0.0;

            foreach (var ship in ships)
            {
                if (ship == null || ship.Slots == null)
                    continue;

                foreach (var slot in ship.Slots)
                {
                    if (slot == null || slot.Equipment == null || slot.Equipment.ID <= 0)
                        continue;

                    var item = slot.Equipment;
                    if (item.ID == EquipmentIDSmoke)
                    {
                        n += 1;
                        totalSmokeRemodel += item.Remodel;
                        result.HasSmoke = true;
                    }
                    else if (item.ID == EquipmentIDSmokeKai)
                    {
                        n += 2;
                        totalSmokeKaiRemodel += item.Remodel;
                        result.HasSmoke = true;
                    }
                }
            }

            if (!result.HasSmoke)
                return result;

            // kc-web Fleet.getSmokeTriggerRate2 (仮説2 / Xe), which is the
            // variant used by the current FleetInfoHeader.
            var r = 0.3 * totalSmokeRemodel + 0.5 * totalSmokeKaiRemodel;
            var flagshipLuck = ships[0] != null ? ships[0].Luck : 0;
            var k = Math.Ceiling(Math.Sqrt(flagshipLuck) + r);
            var triggerRate = 1 - Math.Max(3.2 - 0.2 * k - n, 0);

            double single;
            double doubleLayer;
            double triple;

            if (n >= 3 || (n + 0.2 * r) >= 3)
            {
                triple = Math.Min(
                    3 * Math.Ceiling(5 * n + 1.5 * Math.Sqrt(flagshipLuck) + r - 15) + 1,
                    100);
                doubleLayer = 30 - (triple > 70 ? triple - 70 : 0);
                single = Math.Max(100 - triple - doubleLayer, 0);
                result.LayerRatePercents[0] = single * triggerRate;
                result.LayerRatePercents[1] = doubleLayer * triggerRate;
                result.LayerRatePercents[2] = triple * triggerRate;
            }
            else if (n == 2)
            {
                triple = 0;
                doubleLayer = Math.Min(
                    3 * Math.Ceiling(5 * n + 1.5 * Math.Sqrt(flagshipLuck) + r - 5) + 1,
                    100);
                single = Math.Max(100 - triple - doubleLayer, 0);
                result.LayerRatePercents[0] = single * triggerRate;
                result.LayerRatePercents[1] = doubleLayer * triggerRate;
                result.LayerRatePercents[2] = triple * triggerRate;
            }
            else if (n < 1)
            {
                return result;
            }
            else
            {
                result.LayerRatePercents[0] = Math.Max(100 * triggerRate, 0);
                result.LayerRatePercents[1] = 0;
                result.LayerRatePercents[2] = 0;
            }

            result.TotalRatePercent =
                result.LayerRatePercents[0] +
                result.LayerRatePercents[1] +
                result.LayerRatePercents[2];
            return result;
        }

        internal static FleetTransportPowerResult CalculateTransportPower(IList<CapabilityShip> ships)
        {
            var result = new FleetTransportPowerResult();
            var totalTp = 0.0;
            var totalTp2 = 0.0;
            var hasAdditionalTp = false;

            if (ships != null)
            {
                foreach (var ship in ships)
                {
                    if (ship == null)
                        continue;

                    var shipTp = GetShipTransportPower(ship.Type);
                    var shipTp2 = shipTp * 0.75;

                    if (ship.Slots != null)
                    {
                        foreach (var slot in ship.Slots)
                        {
                            if (slot == null || slot.Equipment == null || slot.Equipment.ID <= 0)
                                continue;

                            var itemTp = GetItemTransportPower(slot.Equipment.Type);
                            shipTp += itemTp;
                            shipTp2 += itemTp * 0.75 + GetItemTransportPower2(slot.Equipment.ID);
                        }
                    }

                    totalTp += shipTp;
                    totalTp2 += shipTp2;

                    if (!hasAdditionalTp && ship.ID == ShipIDKinuKai2)
                    {
                        totalTp += 8;
                        totalTp2 += 8;
                        hasAdditionalTp = true;
                    }
                }
            }

            result.Tp = totalTp;
            result.TpA = (int)Math.Floor(totalTp * 0.7);
            result.Tp2 = (int)Math.Floor(totalTp2);
            result.Tp2A = (int)Math.Floor(result.Tp2 * 0.7);
            return result;
        }

        internal static FleetAntiAirCutInResult CalculateAntiAirCutIn(IList<CapabilityShip> ships)
        {
            var candidates = new List<FleetAntiAirCutInRow>();
            var sequence = 0;

            if (ships != null)
            {
                foreach (var ship in ships)
                {
                    if (ship == null)
                        continue;

                    var ids = AntiAirCutInDetector.GetAvailableIds(ship);
                    foreach (var id in ids)
                    {
                        AntiAirCutInDefinition definition;
                        if (!AntiAirCutInDefinitions.TryGet(id, out definition))
                            continue;

                        candidates.Add(new FleetAntiAirCutInRow
                        {
                            ShipID = ship.ID,
                            ShipName = string.IsNullOrEmpty(ship.DisplayName) ? ship.Name : ship.DisplayName,
                            CutInID = id,
                            Fixed = definition.Fixed,
                            Variable = definition.RateCorr,
                            PriorityIndex = AntiAirCutInDefinitions.GetPriorityIndex(id),
                            Sequence = sequence,
                        });
                        sequence++;
                    }
                }
            }

            candidates.Sort(CompareCandidates);

            var result = new FleetAntiAirCutInResult();
            var remaining = 1.0;
            foreach (var candidate in candidates)
            {
                AntiAirCutInDefinition definition;
                if (!AntiAirCutInDefinitions.TryGet(candidate.CutInID, out definition))
                    continue;

                // kc-web CUT_INS stores the master rate divided by 101.
                var rowRate = remaining * (definition.RatePercent / 101.0);
                candidate.RatePercent = 100 * rowRate;
                remaining -= rowRate;
                result.Rows.Add(candidate);
            }

            result.TotalRatePercent = 100 * (1 - remaining);
            return result;
        }

        static List<double>[] CreateStateLists()
        {
            return new[]
            {
                new List<double>(),
                new List<double>(),
                new List<double>(),
            };
        }

        static double GetAnySelectionRate(IList<double> rates)
        {
            if (rates == null || rates.Count == 0)
                return 0;

            var noSelection = 1.0;
            foreach (var rate in rates)
                noSelection *= 1 - rate;
            return 1 - noSelection;
        }

        static bool IsOneOf(int value, int[] values)
        {
            foreach (var item in values)
            {
                if (item == value)
                    return true;
            }
            return false;
        }

        static double[] GetContactSelectRates(CapabilityEquipment item)
        {
            var scout = (double)item.Scout;

            switch (item.ID)
            {
                case 102:
                    scout = Math.Ceiling(scout + 0.1 * item.Remodel);
                    break;
                case 25:
                case 304:
                case 370:
                case 239:
                    scout = Math.Ceiling(scout + 0.14 * item.Remodel);
                    break;
                case 59:
                case 539:
                case 543:
                    scout = Math.Ceiling(scout + 0.2 * item.Remodel);
                    break;
                case 61:
                    scout = Math.Ceiling(scout + 0.25 * item.Remodel);
                    break;
                case 138:
                case 163:
                    scout = Math.Ceiling(scout + 0.3 * item.Remodel);
                    break;
                case 151:
                case 178:
                    scout = Math.Ceiling(scout + 0.4 * item.Remodel);
                    break;
            }

            return new[]
            {
                Math.Min(scout / 14.0, 1.0),
                Math.Min(scout / 16.0, 1.0),
                Math.Min(scout / 18.0, 1.0),
            };
        }

        static int CompareCandidates(FleetAntiAirCutInRow a, FleetAntiAirCutInRow b)
        {
            var priority = a.PriorityIndex.CompareTo(b.PriorityIndex);
            if (priority != 0)
                return priority;
            return a.Sequence.CompareTo(b.Sequence);
        }

        static double GetShipTransportPower(int type)
        {
            switch (type)
            {
                case TypeDD:
                    return 5;
                case TypeCL:
                    return 2;
                case TypeCT:
                    return 6;
                case TypeCAV:
                    return 4;
                case TypeBBV:
                    return 7;
                case TypeAO:
                case TypeAO2:
                    return 15;
                case TypeAV:
                    return 9;
                case TypeLHA:
                    return 12;
                case TypeSSV:
                    return 1;
                case TypeAS:
                    return 7;
                default:
                    return 0;
            }
        }

        static double GetItemTransportPower(int type)
        {
            switch (type)
            {
                case EquipmentTypeLandingCraft:
                    return 8;
                case EquipmentTypeSupplyTransportContainer:
                    return 5;
                case EquipmentTypeCombatRation:
                    return 1;
                case EquipmentTypeSpecialAmphibiousLandingCraft:
                    return 2;
                default:
                    return 0;
            }
        }

        static double GetItemTransportPower2(int id)
        {
            // kc-web Item.getTransportPower2() current values (2025 fall).
            switch (id)
            {
                case 576:
                    return 18;
                case 230:
                    return 13;
                case 449:
                    return 15;
                case 499:
                    return 14;
                case 514:
                    return 17;
                case 495:
                    return 13;
                case 482:
                    return 13;
                case 355:
                    return 14;
                case 498:
                    return 9;
                case 494:
                    return 11;
                case 436:
                    return 10;
                case 497:
                    return 7;
                case 496:
                    return 5;
                case 166:
                    return 8;
                case 167:
                    return 11;
                case 526:
                    return 12;
                case 525:
                    return 10;
                default:
                    return 0;
            }
        }
    }
}
