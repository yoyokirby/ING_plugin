using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Text;

namespace Sakuno.KanColle.Amatsukaze.Plugin.SlotItemCheck
{
    internal sealed class SlotItemCheckRequirement
    {
        public string EquipmentIDsText { get; set; }
        public string TargetText { get; set; }

        public SlotItemCheckRequirement()
        {
            EquipmentIDsText = string.Empty;
            TargetText = "1";
        }
    }

    internal sealed class SlotItemChecklist
    {
        public string Title { get; set; }
        public List<SlotItemCheckRequirement> Requirements { get; set; }

        public SlotItemChecklist()
        {
            Title = "新清单";
            Requirements = new List<SlotItemCheckRequirement>();
        }
    }

    internal static class SlotItemCheckData
    {
        internal static List<SlotItemChecklist> Parse(string json)
        {
            var result = string.IsNullOrWhiteSpace(json)
                ? new List<SlotItemChecklist>()
                : (JsonConvert.DeserializeObject<List<SlotItemChecklist>>(json) ??
                   new List<SlotItemChecklist>());

            for (var i = 0; i < result.Count; i++)
            {
                var checklist = result[i];
                if (checklist == null)
                {
                    result[i] = new SlotItemChecklist();
                    continue;
                }

                if (checklist.Title == null)
                    checklist.Title = string.Empty;
                if (checklist.Requirements == null)
                    checklist.Requirements = new List<SlotItemCheckRequirement>();

                for (var j = 0; j < checklist.Requirements.Count; j++)
                {
                    var requirement = checklist.Requirements[j];
                    if (requirement == null)
                    {
                        checklist.Requirements[j] = new SlotItemCheckRequirement();
                        continue;
                    }
                    if (requirement.EquipmentIDsText == null)
                        requirement.EquipmentIDsText = string.Empty;
                    if (requirement.TargetText == null)
                        requirement.TargetText = string.Empty;
                }
            }

            return result;
        }

        internal static string Serialize(IList<SlotItemChecklist> checklists)
        {
            return JsonConvert.SerializeObject(checklists ?? new List<SlotItemChecklist>(), Formatting.Indented);
        }
    }

    /// <summary>
    /// Persists the user's checklists in ING's DataStore. The stored shape is a
    /// small JSON array of title/requirements objects; raw input text is kept so
    /// invalid intermediate edits are not silently discarded.
    /// </summary>
    internal sealed class SlotItemCheckSettings
    {
        const string StoreKey = "slotitemcheck.checklists.v1";

        static readonly object InstanceLock = new object();
        static SlotItemCheckSettings s_Instance;

        readonly List<SlotItemChecklist> _checklists = new List<SlotItemChecklist>();

        internal static SlotItemCheckSettings Instance
        {
            get
            {
                lock (InstanceLock)
                {
                    if (s_Instance == null)
                        s_Instance = new SlotItemCheckSettings();
                    return s_Instance;
                }
            }
        }

        internal SlotItemCheckSettings()
        {
            Load();
        }

        internal SlotItemCheckSettings(IEnumerable<SlotItemChecklist> checklists)
        {
            if (checklists != null)
                _checklists.AddRange(checklists);
        }

        internal IList<SlotItemChecklist> Checklists
        {
            get { return _checklists; }
        }

        internal void Save()
        {
            try
            {
                DataStore.Set(StoreKey, SlotItemCheckData.Serialize(_checklists));
            }
            catch (Exception exception)
            {
                SlotItemCheckLog.WriteOnce("slotitemcheck-save", "Saving checklists failed: " + exception);
            }
        }

        void Load()
        {
            try
            {
                byte[] content;
                if (DataStore.TryGet(StoreKey, out content) && content != null)
                {
                    var parsed = SlotItemCheckData.Parse(Encoding.UTF8.GetString(content));
                    _checklists.AddRange(parsed);
                }
            }
            catch (Exception exception)
            {
                SlotItemCheckLog.Write("Loading checklists failed: " + exception);
            }

            SlotItemCheckLog.Write("Loaded SlotItemCheck list count: " +
                _checklists.Count.ToString(System.Globalization.CultureInfo.InvariantCulture));
        }
    }
}
