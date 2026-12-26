using Sakuno.KanColle.Amatsukaze.Game;
using Sakuno.KanColle.Amatsukaze.Game.Models;
using System;
using System.Collections.Generic;

namespace Sakuno.KanColle.Amatsukaze.Plugin.RoutePrediction
{
    internal sealed class RouteFleetSnapshot
    {
        internal RouteFleet Fleet;
        internal bool Combined;
    }

    /// <summary>
    /// Builds the first-fleet routing snapshot from ING's live game state.
    /// This mirrors KantaiHomo's firstFleet() but uses ING's Ship/Equipment
    /// models directly.
    /// </summary>
    internal static class RouteFleetSnapshotBuilder
    {
        internal static RouteFleetSnapshot Build()
        {
            try
            {
                var game = KanColleGame.Current;
                if (game == null || game.Port == null)
                    return null;

                var port = game.Port;
                var fleets = port.Fleets;
                if (fleets == null || fleets.Items == null || fleets.Items.Count == 0)
                    return null;

                var fleet = fleets.Items[0];
                if (fleet == null || fleet.Ships == null || fleet.Ships.Count == 0)
                    return null;

                if (port.Admiral == null || port.Admiral.Level <= 0)
                    return null;

                var hqLevel = port.Admiral.Level;
                var ships = new List<RouteShip>();
                var totalShipBaseLoS = 0.0;
                var totalEquipmentLoS = 0.0;

                for (var i = 0; i < fleet.Ships.Count; i++)
                {
                    var ship = fleet.Ships[i];
                    if (ship == null || ship.Info == null || ship.Info.Type == null)
                        return null;

                    var type = ship.Info.Type.ID;
                    if (type <= 0 || ship.Speed == ShipSpeed.None)
                        return null;

                    var equipmentList = new List<RouteEquipment>();
                    var equipmentMasterLoS = 0;
                    var equipmentContribution = 0.0;

                    if (!AddEquipment(ship, ship.Slots, equipmentList, ref equipmentMasterLoS, ref equipmentContribution))
                        return null;
                    if (ship.ExtraSlot != null)
                    {
                        var one = new[] { ship.ExtraSlot };
                        if (!AddEquipment(ship, one, equipmentList, ref equipmentMasterLoS, ref equipmentContribution))
                            return null;
                    }

                    var baseLoS = ship.Status.LoS - equipmentMasterLoS;
                    if (baseLoS < 0)
                        baseLoS = 0;

                    totalShipBaseLoS += Math.Sqrt(baseLoS);
                    totalEquipmentLoS += equipmentContribution;

                    ships.Add(new RouteShip
                    {
                        Name = ship.Info.Name ?? string.Empty,
                        Type = type,
                        Speed = (int)ship.Speed,
                        Equipment = equipmentList,
                    });
                }

                var scores = RouteLoS.CalculateScores(
                    totalShipBaseLoS,
                    totalEquipmentLoS,
                    ships.Count,
                    hqLevel);
                var correction = RouteLoS.CalculateCorrection(hqLevel);

                return new RouteFleetSnapshot
                {
                    Fleet = new RouteFleet(ships, scores, correction),
                    Combined = port.Fleets.CombinedFleetType != CombinedFleetType.None,
                };
            }
            catch (Exception exception)
            {
                RoutePredictionLog.WriteOnce("first-fleet-build", "Failed to build first fleet snapshot: " + exception);
                return null;
            }
        }

        static bool AddEquipment(
            Ship ship,
            IList<ShipSlot> slots,
            List<RouteEquipment> target,
            ref int masterLoS,
            ref double contribution)
        {
            if (slots == null)
                return true;

            for (var i = 0; i < slots.Count; i++)
            {
                var slot = slots[i];
                if (slot == null || !slot.HasEquipment)
                    continue;

                var equipment = slot.Equipment;
                if (equipment == null || equipment.Info == null || equipment.Info.ID <= 0)
                    return false;

                masterLoS += equipment.Info.LoS;
                contribution += RouteLoS.CalculateEquipmentContribution(
                    equipment.Info.ID,
                    (int)equipment.Info.Type,
                    equipment.Info.LoS,
                    equipment.Level);

                target.Add(new RouteEquipment
                {
                    ID = equipment.Info.ID,
                    Type = (int)equipment.Info.Type,
                });
            }

            return true;
        }
    }
}
