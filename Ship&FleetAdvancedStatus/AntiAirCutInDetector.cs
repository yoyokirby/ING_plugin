using System;
using System.Collections.Generic;

namespace Sakuno.KanColle.Amatsukaze.Plugin.ShipAndFleetAdvancedStatus
{
    /// <summary>
    /// Port of kc-web's anti-air cut-in availability rules.
    /// Source: src/classes/aerialCombat/antiAirCutInRules.ts at the revision noted
    /// in ShipMasterData.DataRevision / ALGORITHM_NOTES.md.
    /// </summary>
    internal static class AntiAirCutInDetector
    {
        // kc-web ITEM constants (equipment master ids).
        const int Kokaku10cmHouka = 71;
        const int Kosha94 = 121;
        const int YamatoRadar = 142;
        const int Pompom = 191;
        const int Kokaku8cmZosetsu = 220;
        const int HunshinKai2 = 274;
        const int Kokaku10cmZosetsu = 275;
        const int Mk30 = 284;
        const int Mk1Fcr = 300;
        const int UpRocket = 301;
        const int GfcsMk37 = 307;
        const int Mk30KaiGfcs = 308;
        const int Mk30Kai = 313;
        const int AtlantaGun = 362;
        const int AtlantaGfcsGun = 363;
        const int YamatoRadarKai = 460;
        const int Syuchu10cm = 464;
        const int HarunaGunKai3 = 502;
        const int HarunaGunKai4 = 503;
        const int KijuZobi = 505;
        const int CKai3H = 529;
        const int AkizukiGunKai = 533;
        const int Kokaku10cmKai = 553;

        // kc-web GBR type2 list (src/classes/constants/ships.ts).
        static readonly int[] BritishType2 = { 67, 78, 82, 88, 108, 112, 134, 135 };

        static readonly Dictionary<int, Func<AntiAirEquipment, bool>> Conditions =
            new Dictionary<int, Func<AntiAirEquipment, bool>>
            {
                { 1, e => e.AllKokaku >= 2 && e.HasRadar },
                { 2, e => e.AllKokaku > 0 && e.AARadar > 0 },
                { 3, e => e.AllKokaku >= 2 },
                { 4, e => e.HasLargeGun && e.HasSanshiki && e.Kosha > 0 && e.AARadar > 0 },
                { 5, e => e.SpecialKokaku >= 2 && e.AARadar > 0 },
                { 6, e => e.HasLargeGun && e.HasSanshiki && e.Kosha > 0 },
                { 7, e => e.AllKokaku > 0 && e.Kosha > 0 && e.AARadar > 0 },
                { 8, e => e.SpecialKokaku > 0 && e.AARadar > 0 },
                { 9, e => e.AllKokaku > 0 && e.Kosha > 0 },
                { 10, e => e.AllKokaku > 0 && e.SpecialKiju > 0 && e.AARadar > 0 },
                { 11, e => e.AllKokaku > 0 && e.SpecialKiju > 0 },
                { 12, e => e.SpecialKiju > 0 && e.KijuAA3Count >= 2 && e.AARadar > 0 },
                { 13, e => e.SpecialKiju > 0 && e.SpecialKokaku > 0 && e.AARadar > 0 },
                { 14, e => e.AllKokaku > 0 && e.AllKiju > 0 && e.AARadar > 0 },
                { 15, e => e.AllKokaku > 0 && e.AllKiju > 0 },
                { 16, e => e.AllKokaku > 0 && e.AllKiju > 0 && e.AARadar > 0 },
                { 17, e => e.AllKokaku > 0 && e.AllKiju > 0 },
                { 18, e => e.SpecialKiju > 0 },
                { 19, e => e.NormalKokaku > 0 && e.SpecialKiju > 0 },
                { 20, e => e.SpecialKiju > 0 },
                { 21, e => e.AllKokaku > 0 && e.AARadar > 0 },
                { 22, e => e.SpecialKiju > 0 },
                { 23, e => e.NormalKiju > 0 },
                { 24, e => e.AllKokaku > 0 && e.NormalKiju > 0 },
                { 25, e => e.AARadar > 0 && e.HasSanshiki && e.Count(HunshinKai2) > 0 },
                { 26, e => e.AARadar > 0 && e.Count(Kokaku10cmZosetsu) > 0 },
                { 27, e => e.AARadar > 0 && e.Count(HunshinKai2) > 0 &&
                           e.Count(Kokaku10cmHouka, Kokaku8cmZosetsu, Kokaku10cmZosetsu) > 0 },
                { 28, e => e.AARadar > 0 && e.Count(HunshinKai2) > 0 },
                { 29, e => e.AllKokaku > 0 && e.AARadar > 0 },
                { 30, e => e.AllKokaku >= 3 },
                { 31, e => e.AllKokaku >= 2 },
                { 32, e => (e.Count(Pompom) > 0 && e.Count(Mk1Fcr, UpRocket) > 0) ||
                           e.Count(UpRocket) >= 2 },
                { 33, e => e.AllKokaku > 0 && e.MaxKijuAA >= 4 },
                { 34, e => e.Count(Mk30KaiGfcs) >= 2 },
                { 35, e => e.Count(Mk30KaiGfcs) > 0 && e.Count(Mk30, Mk30Kai) > 0 },
                { 36, e => e.Count(Mk30, Mk30Kai) >= 2 && e.Count(GfcsMk37) > 0 },
                { 37, e => e.Count(Mk30Kai) >= 2 },
                { 38, e => e.Count(AtlantaGfcsGun) >= 2 },
                { 39, e => e.Count(AtlantaGfcsGun) > 0 && e.Count(AtlantaGun) > 0 },
                { 40, e => e.Count(AtlantaGfcsGun, AtlantaGun) >= 2 && e.Count(GfcsMk37) > 0 },
                { 41, e => e.Count(AtlantaGfcsGun, AtlantaGun) >= 2 },
                { 42, e => e.Count(YamatoRadar, YamatoRadarKai) > 0 &&
                           e.Count(Syuchu10cm) >= 2 && e.MaxKijuAA >= 6 },
                { 43, e => e.Count(YamatoRadar, YamatoRadarKai) > 0 &&
                           e.Count(Syuchu10cm) >= 2 },
                { 44, e => e.Count(YamatoRadar, YamatoRadarKai) > 0 &&
                           e.Count(Syuchu10cm) > 0 && e.MaxKijuAA >= 6 },
                { 45, e => e.Count(YamatoRadar, YamatoRadarKai) > 0 &&
                           e.Count(Syuchu10cm) > 0 },
                { 46, e => e.SpecialKiju > 0 && e.AARadar > 0 &&
                           e.Count(HarunaGunKai3, HarunaGunKai4) > 0 },
                { 47, e => e.Count(CKai3H) >= 2 ||
                           (e.Count(CKai3H) > 0 && (e.HasAA4Radar || e.Count(KijuZobi) > 0)) },
                { 48, e => e.Count(AkizukiGunKai) >= 2 && e.HasAA4Radar },
                { 49, e => e.SpecialKokaku >= 2 && e.AARadar > 0 },
                { 50, e => e.Count(AkizukiGunKai, Kokaku10cmKai) >= 2 &&
                           e.HasAA4Radar && e.Count(Kosha94) > 0 },
                { 51, e => e.Count(AkizukiGunKai, Kokaku10cmKai) > 0 &&
                           e.HasAA4Radar && e.MaxKijuAA >= 5 },
                { 52, e => e.Count(Kokaku10cmKai) >= 2 && e.Count(Kosha94) > 0 },
                { 53, e => e.MaxKokakuAA >= 9 && e.HasAA4Radar },
            };

        internal static IList<int> GetAvailableIds(CapabilityShip ship)
        {
            var result = new List<int>();
            if (ship == null)
                return result;

            var equipment = Summarize(ship);
            if (equipment == null)
                return result;

            foreach (var id in GetCandidateIds(ship))
            {
                Func<AntiAirEquipment, bool> condition;
                if (Conditions.TryGetValue(id, out condition) && condition(equipment))
                    result.Add(id);
            }

            result.Sort();
            return result;
        }

        static AntiAirEquipment Summarize(CapabilityShip ship)
        {
            var equipment = new AntiAirEquipment();

            if (ship.Slots == null)
                return null;

            foreach (var slot in ship.Slots)
            {
                if (slot == null || slot.Equipment == null || slot.Equipment.ID <= 0)
                    continue;

                var item = slot.Equipment;
                equipment.ItemIDs.Add(item.ID);

                if (item.Icon == 11)
                {
                    equipment.HasRadar = true;
                    if (item.AntiAir >= 4)
                        equipment.HasAA4Radar = true;
                    if (item.AntiAir > 1)
                        equipment.AARadar++;
                }

                if (item.Icon == 16)
                {
                    equipment.AllKokaku++;
                    if (item.AntiAir >= 8)
                        equipment.SpecialKokaku++;
                    else
                        equipment.NormalKokaku++;
                    equipment.MaxKokakuAA = Math.Max(equipment.MaxKokakuAA, item.AntiAir);
                }

                if (item.Type == 21)
                {
                    equipment.AllKiju++;
                    if (item.AntiAir >= 9)
                        equipment.SpecialKiju++;
                    else
                        equipment.NormalKiju++;
                    equipment.MaxKijuAA = Math.Max(equipment.MaxKijuAA, item.AntiAir);
                    if (item.AntiAir >= 3)
                        equipment.KijuAA3Count++;
                }

                if (item.Type == 3)
                    equipment.HasLargeGun = true;

                if (item.Type == 18)
                    equipment.HasSanshiki = true;

                if (item.Type == 36)
                    equipment.Kosha++;
            }

            return equipment.ItemIDs.Count == 0 ? null : equipment;
        }

        static HashSet<int> GetCandidateIds(CapabilityShip ship)
        {
            var ids = new HashSet<int>();

            // 汎用
            AddAll(ids, 4, 6, 9, 12);

            // 秋月型以外
            if (ship.Type2 != 54)
                AddAll(ids, 5, 7, 8);

            // 摩耶改二 / 飛龍改三 / 北上改三以外
            if (ship.ID != 428 && ship.ID != 1031 && ship.ID != 1071)
                ids.Add(13);

            switch (ship.ID)
            {
                case 426:
                case 981:
                case 982:
                case 983:
                case 986:
                case 987:
                case 1033:
                case 1035:
                case 1040:
                    AddAll(ids, 49, 50, 51, 52);
                    break;
            }

            switch (ship.ID)
            {
                case 428:
                    AddAll(ids, 10, 11);
                    break;
                case 141:
                    AddAll(ids, 14, 15);
                    break;
                case 470:
                    AddAll(ids, 16, 17);
                    break;
                case 622:
                    ids.Add(16);
                    break;
                case 418:
                    ids.Add(18);
                    break;
                case 487:
                    AddAll(ids, 19, 20);
                    break;
                case 488:
                case 750:
                    ids.Add(21);
                    break;
                case 548:
                    ids.Add(22);
                    break;
                case 539:
                case 530:
                    ids.Add(23);
                    break;
                case 478:
                    ids.Add(24);
                    break;
                case 82:
                case 88:
                case 553:
                case 554:
                    AddAll(ids, 25, 28);
                    break;
                case 148:
                    ids.Add(28);
                    break;
                case 557:
                case 558:
                    ids.Add(29);
                    break;
                case 477:
                    AddAll(ids, 24, 30, 31);
                    break;
                case 579:
                case 630:
                    AddAll(ids, 30, 33);
                    break;
                case 546:
                    AddAll(ids, 26, 28, 42, 43, 44, 45);
                    break;
                case 911:
                case 916:
                    AddAll(ids, 26, 42, 43, 44, 45);
                    break;
                case 593:
                    ids.Add(46);
                    break;
                case 979:
                    AddAll(ids, 17, 18, 31);
                    break;
                case 1031:
                    AddAll(ids, 10, 11, 27, 53);
                    break;
                case 961:
                case 1035:
                    AddAll(ids, 15, 16, 21, 24);
                    break;
                case 1040:
                    AddAll(ids, 2, 21, 34, 35, 36, 48);
                    break;
                case 1071:
                    AddAll(ids, 10, 14, 21, 49, 53);
                    break;
            }

            if (ship.Type2 == 54)
            {
                AddAll(ids, 1, 2, 3, 50, 52);

                if (ship.Version >= 1)
                    ids.Add(48);
            }

            if (ship.Type2 == 52)
                ids.Add(27);

            if (Contains(BritishType2, ship.Type2))
                ids.Add(32);

            if (ship.Type2 == 6 && ship.Version >= 2)
                ids.Add(32);

            if (ship.Type2 == 91)
                AddAll(ids, 34, 35, 36, 37);

            if (ship.Type2 == 99)
                AddAll(ids, 38, 39, 40, 41);

            if (ship.Type2 == 23 && ship.AntiAir >= 70)
                ids.Add(47);

            return ids;
        }

        static void AddAll(HashSet<int> set, params int[] values)
        {
            foreach (var value in values)
                set.Add(value);
        }

        static bool Contains(int[] values, int value)
        {
            foreach (var candidate in values)
            {
                if (candidate == value)
                    return true;
            }
            return false;
        }

        sealed class AntiAirEquipment
        {
            public int NormalKokaku;
            public int SpecialKokaku;
            public int AllKokaku;
            public int NormalKiju;
            public int SpecialKiju;
            public int AllKiju;
            public int AARadar;
            public int Kosha;
            public bool HasRadar;
            public bool HasAA4Radar;
            public bool HasLargeGun;
            public bool HasSanshiki;
            public int MaxKokakuAA;
            public int MaxKijuAA;
            public int KijuAA3Count;
            public readonly List<int> ItemIDs = new List<int>();

            public int Count(params int[] ids)
            {
                var count = 0;
                foreach (var itemID in ItemIDs)
                {
                    foreach (var id in ids)
                    {
                        if (itemID == id)
                        {
                            count++;
                            break;
                        }
                    }
                }
                return count;
            }
        }
    }
}
