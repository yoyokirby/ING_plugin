using System;
using System.Collections.Generic;
using System.Globalization;

namespace Sakuno.KanColle.Amatsukaze.Plugin.ShipAndFleetAdvancedStatus
{
    internal enum ShipCapabilityKind
    {
        OpeningAsw = 1,
        AntiAirCutIn = 2,
        RocketBarrage = 3,
    }

    internal sealed class CapabilityEquipment
    {
        public int ID { get; set; }
        public int Type { get; set; }
        public int Icon { get; set; }
        public int AntiAir { get; set; }
        public int ASW { get; set; }
        public int DiveBomberAttack { get; set; }
        public int Accuracy { get; set; }
        public int Scout { get; set; }
        public bool IsPlane { get; set; }
        public int Remodel { get; set; }
    }

    internal sealed class CapabilitySlot
    {
        public CapabilityEquipment Equipment { get; set; }
        public int FullSlot { get; set; }
    }

    internal sealed class CapabilityShip
    {
        public int ID { get; set; }
        public string Name { get; set; }
        public string DisplayName { get; set; }
        public int Type { get; set; }
        public int Type2 { get; set; }
        public int Version { get; set; }
        public int Level { get; set; }

        /// <summary>
        /// ING API range (api_leng). This includes the visible equipment range
        /// but not kc-web's hidden range-extension item bonuses.
        /// </summary>
        public int Range { get; set; }

        public int MinAsw { get; set; }
        public int MaxAsw { get; set; }

        /// <summary>Master anti-air value used by kc-web's ship selection rules.</summary>
        public int AntiAir { get; set; }

        /// <summary>Current base anti-air without equipment (ING ShipStatus.AABase.Current).</summary>
        public int BaseAA { get; set; }

        /// <summary>Current displayed ASW (ING ShipStatus.ASW, which includes equipment).</summary>
        public int DisplayASW { get; set; }

        public int Luck { get; set; }

        public IList<CapabilitySlot> Slots { get; private set; }

        public CapabilityShip()
        {
            Slots = new List<CapabilitySlot>();
        }
    }

    internal sealed class ShipCapabilityResult
    {
        public bool CanOpeningAsw { get; set; }
        public double RocketBarrageRate { get; set; }
        public IList<int> AntiAirCutInIds { get; set; }

        public bool CanAntiAirCutIn
        {
            get { return AntiAirCutInIds != null && AntiAirCutInIds.Count > 0; }
        }

        public bool CanRocketBarrage
        {
            get { return RocketBarrageRate > 0; }
        }

        public IList<ShipCapabilityKind> GetActiveKinds()
        {
            var kinds = new List<ShipCapabilityKind>();
            if (CanOpeningAsw)
                kinds.Add(ShipCapabilityKind.OpeningAsw);
            if (CanAntiAirCutIn)
                kinds.Add(ShipCapabilityKind.AntiAirCutIn);
            if (CanRocketBarrage)
                kinds.Add(ShipCapabilityKind.RocketBarrage);
            return kinds;
        }

        /// <summary>
        /// A stable, display-oriented key used to avoid rebuilding the row
        /// controls every timer tick when nothing visible has changed.
        /// </summary>
        public string GetDisplayKey()
        {
            string ids = string.Empty;
            if (AntiAirCutInIds != null)
                ids = string.Join(",", AntiAirCutInIds);

            return (CanOpeningAsw ? "1" : "0") +
                   (CanAntiAirCutIn ? "1" : "0") +
                   (CanRocketBarrage ? "1" : "0") +
                   "|" + Math.Round(RocketBarrageRate, 1).ToString("0.0", CultureInfo.InvariantCulture) +
                   "|" + ids;
        }
    }
}
