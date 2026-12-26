using Sakuno.KanColle.Amatsukaze.Game;
using Sakuno.KanColle.Amatsukaze.Game.Models;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Sakuno.KanColle.Amatsukaze.Plugin.SlotItemCheck
{
    internal sealed class SlotItemInventoryCounts
    {
        internal int UnlockedUnequipped;
        internal int UnlockedEquipped;
        internal int LockedUnequipped;
        internal int LockedEquipped;

        internal int UnlockedTotal
        {
            get { return UnlockedUnequipped + UnlockedEquipped; }
        }

        internal int LockedTotal
        {
            get { return LockedUnequipped + LockedEquipped; }
        }

        internal int UnequippedTotal
        {
            get { return UnlockedUnequipped + LockedUnequipped; }
        }

        internal int EquippedTotal
        {
            get { return UnlockedEquipped + LockedEquipped; }
        }

        internal int Total
        {
            get { return UnlockedTotal + LockedTotal; }
        }
    }

    internal sealed class SlotItemInventory
    {
        readonly Dictionary<int, SlotItemInventoryCounts> _counts =
            new Dictionary<int, SlotItemInventoryCounts>();

        internal void Add(int masterID, bool locked, bool equipped)
        {
            if (masterID <= 0)
                return;

            SlotItemInventoryCounts counts;
            if (!_counts.TryGetValue(masterID, out counts))
            {
                counts = new SlotItemInventoryCounts();
                _counts[masterID] = counts;
            }

            if (locked)
            {
                if (equipped)
                    counts.LockedEquipped++;
                else
                    counts.LockedUnequipped++;
            }
            else
            {
                if (equipped)
                    counts.UnlockedEquipped++;
                else
                    counts.UnlockedUnequipped++;
            }
        }

        internal SlotItemInventoryCounts GetCounts(int masterID)
        {
            SlotItemInventoryCounts counts;
            return _counts.TryGetValue(masterID, out counts) ? counts : new SlotItemInventoryCounts();
        }

        internal int EquipmentTotal
        {
            get
            {
                var total = 0;
                foreach (var pair in _counts)
                    total += pair.Value.Total;
                return total;
            }
        }

        internal string Signature()
        {
            var keys = new List<int>(_counts.Keys);
            keys.Sort();
            var builder = new StringBuilder();
            for (var i = 0; i < keys.Count; i++)
            {
                var id = keys[i];
                var counts = _counts[id];
                builder.Append(id.ToString(CultureInfo.InvariantCulture)).Append(':')
                    .Append(counts.UnlockedUnequipped.ToString(CultureInfo.InvariantCulture)).Append(',')
                    .Append(counts.UnlockedEquipped.ToString(CultureInfo.InvariantCulture)).Append(',')
                    .Append(counts.LockedUnequipped.ToString(CultureInfo.InvariantCulture)).Append(',')
                    .Append(counts.LockedEquipped.ToString(CultureInfo.InvariantCulture)).Append(';');
            }
            return builder.ToString();
        }

        internal static SlotItemInventory BuildFromGame()
        {
            var inventory = new SlotItemInventory();
            try
            {
                var game = KanColleGame.Current;
                if (game == null || game.Port == null)
                    return inventory;

                var port = game.Port;
                var equippedIDs = new HashSet<int>();
                var equippedList = new List<Equipment>();

                if (port.Ships != null)
                {
                    foreach (var ship in port.Ships.Values)
                    {
                        if (ship == null || ship.EquipedEquipment == null)
                            continue;

                        for (var i = 0; i < ship.EquipedEquipment.Count; i++)
                        {
                            var equipment = ship.EquipedEquipment[i];
                            if (equipment == null || equipment.ID <= 0)
                                continue;
                            equippedIDs.Add(equipment.ID);
                            equippedList.Add(equipment);
                        }
                    }
                }

                var seen = new HashSet<int>();
                if (port.Equipment != null)
                {
                    foreach (var equipment in port.Equipment.Values)
                    {
                        if (equipment == null || equipment.ID <= 0 ||
                            equipment.Info == null || equipment.Info.ID <= 0)
                        {
                            continue;
                        }

                        if (!seen.Add(equipment.ID))
                            continue;

                        inventory.Add(equipment.Info.ID, equipment.IsLocked, equippedIDs.Contains(equipment.ID));
                    }
                }

                // Defensive fallback: normally all equipped items are also in
                // Port.Equipment (api_require_info), but do not lose one if the
                // inventory table is temporarily incomplete.
                for (var i = 0; i < equippedList.Count; i++)
                {
                    var equipment = equippedList[i];
                    if (equipment.Info == null || equipment.Info.ID <= 0)
                        continue;
                    if (!seen.Add(equipment.ID))
                        continue;
                    inventory.Add(equipment.Info.ID, equipment.IsLocked, true);
                }
            }
            catch (Exception exception)
            {
                SlotItemCheckLog.WriteOnce("slotitemcheck-inventory", "Building equipment inventory failed: " + exception);
            }

            return inventory;
        }
    }

    internal enum SlotItemCheckRequirementState
    {
        Invalid,
        Ready,
        Strip,
        Shortage,
    }

    internal enum SlotItemChecklistState
    {
        Empty,
        Invalid,
        Ready,
        Strip,
        Shortage,
    }

    internal sealed class SlotItemCheckRequirementResult
    {
        internal bool Valid;
        internal string Error = string.Empty;
        internal List<int> EquipmentIDs = new List<int>();
        internal int Target;
        internal int UnlockedTotal;
        internal int UnlockedUnequipped;
        internal int UnlockedEquipped;
        internal int LockedTotal;
        internal int LockedUnequipped;
        internal int LockedEquipped;
        internal bool UnlockedTotalOK;
        internal bool UnlockedUnequippedOK;
        internal int MissingUnlocked;
        internal int MissingUnequipped;
        internal SlotItemCheckRequirementState State;

        internal int UnlockedUnequippedPlusLockedUnequipped
        {
            get { return UnlockedUnequipped + LockedUnequipped; }
        }

        internal int UnlockedEquippedPlusLockedEquipped
        {
            get { return UnlockedEquipped + LockedEquipped; }
        }
    }

    internal sealed class SlotItemCheckResult
    {
        internal SlotItemChecklistState State;
        internal readonly List<SlotItemCheckRequirementResult> Requirements =
            new List<SlotItemCheckRequirementResult>();
    }

    internal static class SlotItemCheckParser
    {
        static readonly char[] Separators = { '+', '＋', ',', '，', '、', ';', '；', ' ', '\t', '\r', '\n' };

        internal static bool TryParseEquipmentIDs(
            string text,
            out List<int> ids,
            out string error)
        {
            ids = new List<int>();
            error = string.Empty;
            if (string.IsNullOrWhiteSpace(text))
            {
                error = "请填写装备 ID。";
                return false;
            }

            var seen = new HashSet<int>();
            foreach (var token in text.Split(Separators, StringSplitOptions.RemoveEmptyEntries))
            {
                int id;
                if (!int.TryParse(token.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out id) ||
                    id <= 0)
                {
                    error = "装备 ID 只能是正整数（多个 ID 用 + 分隔）。";
                    ids.Clear();
                    return false;
                }

                if (seen.Add(id))
                    ids.Add(id);
            }

            if (ids.Count == 0)
            {
                error = "请填写装备 ID。";
                return false;
            }

            return true;
        }

        internal static bool TryParseTarget(string text, out int target, out string error)
        {
            error = string.Empty;
            if (!int.TryParse((text ?? string.Empty).Trim(), NumberStyles.Integer,
                CultureInfo.InvariantCulture, out target) || target <= 0)
            {
                target = 0;
                error = "目标数量只能是正整数。";
                return false;
            }
            return true;
        }
    }

    internal static class SlotItemCheckEvaluator
    {
        internal static SlotItemCheckRequirementResult EvaluateRequirement(
            SlotItemCheckRequirement requirement,
            SlotItemInventory inventory)
        {
            var result = new SlotItemCheckRequirementResult();
            if (requirement == null)
            {
                result.Error = "要求为空。";
                return result;
            }

            List<int> ids;
            string idError;
            var idsOK = SlotItemCheckParser.TryParseEquipmentIDs(
                requirement.EquipmentIDsText, out ids, out idError);
            int target;
            string targetError;
            var hasTarget = SlotItemCheckParser.TryParseTarget(
                requirement.TargetText, out target, out targetError);

            var errors = new List<string>();
            if (!idsOK)
                errors.Add(idError);
            if (!hasTarget)
                errors.Add(targetError);
            if (errors.Count > 0)
            {
                result.Error = string.Join(" ", errors.ToArray());
                return result;
            }

            result.Valid = true;
            result.EquipmentIDs = ids;
            result.Target = target;

            var unlockedUnequipped = 0;
            var unlockedEquipped = 0;
            var lockedUnequipped = 0;
            var lockedEquipped = 0;
            for (var i = 0; i < ids.Count; i++)
            {
                var counts = inventory != null ? inventory.GetCounts(ids[i]) : new SlotItemInventoryCounts();
                unlockedUnequipped += counts.UnlockedUnequipped;
                unlockedEquipped += counts.UnlockedEquipped;
                lockedUnequipped += counts.LockedUnequipped;
                lockedEquipped += counts.LockedEquipped;
            }

            result.UnlockedUnequipped = unlockedUnequipped;
            result.UnlockedEquipped = unlockedEquipped;
            result.UnlockedTotal = unlockedUnequipped + unlockedEquipped;
            result.LockedUnequipped = lockedUnequipped;
            result.LockedEquipped = lockedEquipped;
            result.LockedTotal = lockedUnequipped + lockedEquipped;
            result.UnlockedTotalOK = result.UnlockedTotal >= target;
            result.UnlockedUnequippedOK = result.UnlockedUnequipped >= target;
            result.MissingUnlocked = Math.Max(0, target - result.UnlockedTotal);
            result.MissingUnequipped = Math.Max(0, target - result.UnlockedUnequipped);

            if (result.UnlockedUnequippedOK)
                result.State = SlotItemCheckRequirementState.Ready;
            else if (result.UnlockedTotalOK)
                result.State = SlotItemCheckRequirementState.Strip;
            else
                result.State = SlotItemCheckRequirementState.Shortage;

            return result;
        }

        internal static SlotItemCheckResult EvaluateChecklist(
            SlotItemChecklist checklist,
            SlotItemInventory inventory)
        {
            var result = new SlotItemCheckResult();
            if (checklist == null || checklist.Requirements == null || checklist.Requirements.Count == 0)
            {
                result.State = SlotItemChecklistState.Empty;
                return result;
            }

            var anyInvalid = false;
            var anyShortage = false;
            var anyStrip = false;
            for (var i = 0; i < checklist.Requirements.Count; i++)
            {
                var requirement = EvaluateRequirement(checklist.Requirements[i], inventory);
                result.Requirements.Add(requirement);
                if (!requirement.Valid)
                    anyInvalid = true;
                else if (requirement.State == SlotItemCheckRequirementState.Shortage)
                    anyShortage = true;
                else if (requirement.State == SlotItemCheckRequirementState.Strip)
                    anyStrip = true;
            }

            if (anyInvalid)
                result.State = SlotItemChecklistState.Invalid;
            else if (anyShortage)
                result.State = SlotItemChecklistState.Shortage;
            else if (anyStrip)
                result.State = SlotItemChecklistState.Strip;
            else
                result.State = SlotItemChecklistState.Ready;
            return result;
        }
    }
}
