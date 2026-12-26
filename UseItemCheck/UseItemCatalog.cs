using Sakuno.KanColle.Amatsukaze.Game;
using Sakuno.KanColle.Amatsukaze.Game.Models;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using System.Text;

namespace Sakuno.KanColle.Amatsukaze.Plugin.UseItemCheck
{
    internal sealed class UseItemEntry
    {
        internal int ID;
        internal string Name;
        internal int Count;
    }

    internal static class UseItemCatalog
    {
        // These six useitem icons represent pieces of equipment, not useitems.
        // Their real quantity is the number of matching equipment instances in
        // Port.Equipment (including equipment currently equipped on ships).
        static readonly int[] EquipmentBackedUseItemIDs = { 50, 51, 66, 67, 69, 76 };
        static readonly int[] EquipmentMasterIDs = { 42, 43, 145, 146, 150, 241 };

        // These four are not inventory items. The user explicitly does not
        // want the resource counters (api_material[0..3]) shown as useitems.
        internal static bool IsDisplayedID(int id)
        {
            if (id <= 0)
                return false;
            return id < 31 || id > 34;
        }

        internal static List<UseItemEntry> BuildForGame()
        {
            var names = new Dictionary<int, string>();
            var counts = new Dictionary<int, int>();
            int? medalCount = null;

            try
            {
                var game = KanColleGame.Current;
                if (game != null)
                {
                    // Counts normally come from api_get_member/require_info's
                    // api_useitem through ING's Port.UpdateItemCount.
                    if (game.Port != null && game.Port.Items != null)
                    {
                        foreach (var pair in game.Port.Items)
                        {
                            if (pair.Key > 0)
                                counts[pair.Key] = pair.Value;
                        }
                    }

                    if (game.MasterInfo != null && game.MasterInfo.Items != null)
                    {
                        // IDTable<T>'s indexer is keyed by ID, not by list
                        // position. Use enumeration so item ID 0 cannot be
                        // looked up as if it were an array index.
                        foreach (var item in game.MasterInfo.Items)
                        {
                            if (item == null || item.ID <= 0)
                                continue;

                            var name = string.Empty;
                            try
                            {
                                name = item.TranslatedName;
                            }
                            catch
                            {
                                name = item.Name;
                            }
                            if (string.IsNullOrEmpty(name))
                                name = item.Name;
                            names[item.ID] = name ?? string.Empty;
                        }
                    }

                    if (game.Port != null)
                    {
                        // These eight values come from api_port/port's
                        // api_material (ING exposes them through Materials).
                        var materials = game.Port.Materials;
                        if (materials != null)
                        {
                            ApplyMaterialCounts(
                                counts,
                                materials.Bucket,
                                materials.InstantConstruction,
                                materials.DevelopmentMaterial,
                                materials.ImprovementMaterial);
                        }

                        // api_basic.api_medals = 甲種勲章. ING exposes the raw
                        // Basic payload only internally, so read it from the
                        // wrapped Admiral without modifying ING.
                        medalCount = ReadAdmiralMedals(game.Port.Admiral);
                        if (medalCount.HasValue)
                            counts[61] = medalCount.Value;

                        // Emergency repair personnel/goddess, rations,
                        // canned saury and underway replenishment are
                        // equipment. Count Port.Equipment instead of api_useitem.
                        ApplyEquipmentCounts(counts, game.Port.Equipment);
                    }
                }
            }
            catch (Exception exception)
            {
                UseItemCheckLog.WriteOnce("useitem-read", "Reading useitem data failed: " + exception);
            }

            if (counts.Count > 0 || names.Count > 0)
            {
                UseItemCheckLog.WriteOnce("useitem-source",
                    "UseItem catalog source: names=" +
                    names.Count.ToString(CultureInfo.InvariantCulture) + ", counts=" +
                    counts.Count.ToString(CultureInfo.InvariantCulture) +
                    (medalCount.HasValue ? ", medals=" + medalCount.Value.ToString(CultureInfo.InvariantCulture) : string.Empty));
            }

            return Build(names, counts);
        }

        internal static void ApplyMaterialCounts(
            IDictionary<int, int> counts,
            int bucket,
            int instantConstruction,
            int developmentMaterial,
            int improvementMaterial)
        {
            if (counts == null)
                return;

            counts[1] = bucket;
            counts[2] = instantConstruction;
            counts[3] = developmentMaterial;
            counts[4] = improvementMaterial;
        }

        internal static void ApplyEquipmentCounts(
            IDictionary<int, int> counts,
            IEnumerable<Equipment> equipment)
        {
            if (counts == null)
                return;

            for (var i = 0; i < EquipmentBackedUseItemIDs.Length; i++)
                counts[EquipmentBackedUseItemIDs[i]] = 0;

            if (equipment == null)
                return;

            foreach (var item in equipment)
            {
                if (item == null || item.Info == null)
                    continue;

                var masterID = item.Info.ID;
                for (var i = 0; i < EquipmentMasterIDs.Length; i++)
                {
                    if (masterID == EquipmentMasterIDs[i])
                    {
                        counts[EquipmentBackedUseItemIDs[i]] =
                            counts[EquipmentBackedUseItemIDs[i]] + 1;
                        break;
                    }
                }
            }
        }

        internal static int? ReadAdmiralMedals(Admiral admiral)
        {
            if (admiral == null)
                return null;

            try
            {
                object raw = null;
                var type = admiral.GetType();
                while (type != null && raw == null)
                {
                    var rawProperty = type.GetProperty(
                        "RawData",
                        BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
                    if (rawProperty != null)
                        raw = rawProperty.GetValue(admiral, null);
                    type = type.BaseType;
                }

                if (raw == null)
                    return null;

                var medalsProperty = raw.GetType().GetProperty(
                    "Medals",
                    BindingFlags.Instance | BindingFlags.Public);
                if (medalsProperty == null)
                    return null;

                var value = medalsProperty.GetValue(raw, null);
                if (value is int)
                    return (int)value;
            }
            catch (Exception exception)
            {
                UseItemCheckLog.WriteOnce("medal-read", "Reading api_basic.api_medals failed: " + exception);
            }

            return null;
        }

        internal static List<UseItemEntry> Build(
            IDictionary<int, string> names,
            IDictionary<int, int> counts)
        {
            var ids = new SortedSet<int>();
            if (names != null)
            {
                foreach (var pair in names)
                {
                    if (pair.Key > 0)
                        ids.Add(pair.Key);
                }
            }
            if (counts != null)
            {
                foreach (var pair in counts)
                {
                    if (pair.Key > 0)
                        ids.Add(pair.Key);
                }
            }

            var result = new List<UseItemEntry>(ids.Count);
            foreach (var id in ids)
            {
                if (!IsDisplayedID(id))
                    continue;

                string name = null;
                if (names != null)
                    names.TryGetValue(id, out name);
                if (string.IsNullOrEmpty(name))
                    name = "ID " + id.ToString(CultureInfo.InvariantCulture);

                int count = 0;
                if (counts != null)
                    counts.TryGetValue(id, out count);
                if (count < 0)
                    count = 0;

                result.Add(new UseItemEntry
                {
                    ID = id,
                    Name = name,
                    Count = count,
                });
            }
            return result;
        }

        internal static string Signature(IList<UseItemEntry> entries)
        {
            var builder = new StringBuilder();
            if (entries == null)
                return string.Empty;
            for (var i = 0; i < entries.Count; i++)
            {
                var entry = entries[i];
                builder.Append(entry.ID.ToString(CultureInfo.InvariantCulture))
                    .Append('\u001F')
                    .Append(entry.Count.ToString(CultureInfo.InvariantCulture))
                    .Append('\u001F')
                    .Append(entry.Name ?? string.Empty)
                    .Append('\u001E');
            }
            return builder.ToString();
        }
    }
}
