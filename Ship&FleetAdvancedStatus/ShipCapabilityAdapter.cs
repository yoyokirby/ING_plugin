using Sakuno.KanColle.Amatsukaze.Game.Models;
using System;
using System.Collections.Generic;

namespace Sakuno.KanColle.Amatsukaze.Plugin.ShipAndFleetAdvancedStatus
{
    internal static class ShipCapabilityAdapter
    {
        internal static CapabilityShip Create(Ship ship)
        {
            if (ship == null || ship.Info == null || ship.Info.ID <= 0)
                return null;

            var info = ship.Info;
            var result = new CapabilityShip();
            result.ID = info.ID;
            result.DisplayName = string.IsNullOrEmpty(info.TranslatedName) ? info.Name : info.TranslatedName;

            ShipMasterEntry master;
            if (ShipMasterData.TryGet(info.ID, out master))
            {
                result.Name = master.Name;
                result.Type = master.Type;
                result.Type2 = master.Type2;
                result.Version = master.Version;
                result.MinAsw = master.MinAsw;
                result.MaxAsw = master.MaxAsw;
                result.AntiAir = master.AntiAir;
            }
            else
            {
                result.Name = info.Name ?? string.Empty;
                result.Type = info.Type != null ? info.Type.ID : 0;
                result.Type2 = 0;
                result.Version = 0;
                result.MinAsw = 0;
                result.MaxAsw = 0;
                result.AntiAir = info.AAMaximum;

                ShipAndFleetAdvancedStatusLog.WriteOnce(
                    "unknown-ship-" + info.ID,
                    "Ship ID " + info.ID + " (" + (info.Name ?? "?") +
                    ") is not in the embedded kc-web master snapshot; only generic rules are available.");
            }

            result.Level = ship.Level;
            result.Range = (int)ship.Range;

            if (ship.Status != null)
            {
                result.BaseAA = ship.Status.AABase != null ? ship.Status.AABase.Current : 0;
                result.DisplayASW = ship.Status.ASW;
                result.Luck = ship.Status.Luck;
            }

            if (ship.Slots != null)
            {
                foreach (var slot in ship.Slots)
                {
                    if (slot == null || !slot.HasEquipment)
                        continue;

                    var equipment = ConvertEquipment(slot.Equipment);
                    if (equipment == null)
                        continue;

                    result.Slots.Add(new CapabilitySlot
                    {
                        Equipment = equipment,
                        FullSlot = slot.MaxPlaneCount,
                    });
                }
            }

            if (ship.ExtraSlot != null && ship.ExtraSlot.HasEquipment)
            {
                var extra = ConvertEquipment(ship.ExtraSlot.Equipment);
                if (extra != null)
                {
                    result.Slots.Add(new CapabilitySlot
                    {
                        Equipment = extra,
                        FullSlot = 0,
                    });
                }
            }

            return result;
        }

        static CapabilityEquipment ConvertEquipment(Equipment equipment)
        {
            if (equipment == null || equipment.Info == null || equipment.Info.ID <= 0)
                return null;

            var info = equipment.Info;
            return new CapabilityEquipment
            {
                ID = info.ID,
                Type = (int)info.Type,
                Icon = (int)info.Icon,
                AntiAir = info.AA,
                ASW = info.ASW,
                DiveBomberAttack = info.DiveBomberAttack,
                Accuracy = info.Accuracy,
                Scout = info.LoS,
                IsPlane = info.IsPlane,
                Remodel = equipment.Level,
            };
        }

        internal static IList<CapabilityShip> CreateFleetShips(Fleet fleet)
        {
            var result = new List<CapabilityShip>();
            if (fleet == null || fleet.Ships == null)
                return result;

            foreach (var ship in fleet.Ships)
            {
                if (ship == null)
                    continue;

                var model = Create(ship);
                if (model != null)
                    result.Add(model);
            }

            return result;
        }
    }
}
