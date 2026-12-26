using Sakuno.KanColle.Amatsukaze.Game;
using Sakuno.KanColle.Amatsukaze.Game.Models;
using System;
using System.Collections.Generic;

namespace Sakuno.KanColle.Amatsukaze.Plugin.ExpeditionCheck
{
    internal static class ExpeditionFleetSnapshotBuilder
    {
        internal static ExpeditionState Build()
        {
            var state = new ExpeditionState();
            try
            {
                var game = KanColleGame.Current;
                if (game == null || game.Port == null || game.Port.Fleets == null ||
                    game.Port.Fleets.Items == null)
                {
                    AddEmptyFleets(state);
                    return state;
                }

                var fleets = game.Port.Fleets.Items;
                for (var deckId = 2; deckId <= 4; deckId++)
                {
                    var fleet = new ExpeditionFleetState { DeckID = deckId };
                    var index = deckId - 1;
                    if (index >= 0 && index < fleets.Count)
                    {
                        var source = fleets[index];
                        if (source != null && source.Ships != null)
                        {
                            for (var i = 0; i < source.Ships.Count; i++)
                            {
                                var shipState = BuildShip(source.Ships[i]);
                                if (shipState != null)
                                    fleet.Ships.Add(shipState);
                            }
                        }
                    }
                    state.SetFleet(fleet);
                }
            }
            catch (Exception exception)
            {
                ExpeditionCheckLog.WriteOnce(
                    "expedition-snapshot",
                    "Failed to build expedition fleet snapshot: " + exception);
                AddEmptyFleets(state);
            }

            return state;
        }

        static void AddEmptyFleets(ExpeditionState state)
        {
            for (var deckId = 2; deckId <= 4; deckId++)
                state.SetFleet(new ExpeditionFleetState { DeckID = deckId });
        }

        static ExpeditionShipState BuildShip(Ship ship)
        {
            if (ship == null || ship.Info == null || ship.Info.Type == null || ship.Status == null)
                return null;

            var ignoredReconASW = 0;
            var drums = 0;
            CountEquipment(ship.Slots, ref ignoredReconASW, ref drums);
            if (ship.ExtraSlot != null)
                CountEquipment(new[] { ship.ExtraSlot }, ref ignoredReconASW, ref drums);

            var needsResupply = false;
            if (ship.Fuel != null && ship.Fuel.Maximum > 0)
            {
                if (ship.Fuel.Current < ship.Fuel.Maximum ||
                    (ship.Bullet != null && ship.Bullet.Maximum > 0 &&
                     ship.Bullet.Current < ship.Bullet.Maximum))
                {
                    needsResupply = true;
                }
            }

            return new ExpeditionShipState
            {
                Name = ship.Info.Name ?? string.Empty,
                Type = ship.Info.Type.ID,
                Level = ship.Level,
                Firepower = Math.Max(0, ship.Status.Firepower),
                AA = Math.Max(0, ship.Status.AA),
                ASW = Math.Max(0, ship.Status.ASW - ignoredReconASW),
                LoS = Math.Max(0, ship.Status.LoS),
                Condition = ship.Condition,
                NeedsResupply = needsResupply,
                Drums = drums,
            };
        }

        static void CountEquipment(
            IList<ShipSlot> slots,
            ref int ignoredReconASW,
            ref int drums)
        {
            if (slots == null)
                return;

            for (var i = 0; i < slots.Count; i++)
            {
                var slot = slots[i];
                if (slot == null || !slot.HasEquipment || slot.Equipment == null ||
                    slot.Equipment.Info == null || slot.Equipment.Info.ID <= 0)
                {
                    continue;
                }

                var equipment = slot.Equipment;
                if (equipment.Info.ID == ExpeditionCheckEvaluator.DrumMasterID)
                    drums++;

                var type = (int)equipment.Info.Type;
                if (type == 9 || type == 94 || type == 10 || type == 11 || type == 45 || type == 41)
                    ignoredReconASW += equipment.Info.ASW;
            }
        }
    }
}
