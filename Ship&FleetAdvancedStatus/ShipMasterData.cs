using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;

namespace Sakuno.KanColle.Amatsukaze.Plugin.ShipAndFleetAdvancedStatus
{
    internal sealed class ShipMasterEntry
    {
        public int ID { get; set; }
        public string Name { get; set; }
        public int Type { get; set; }
        public int Type2 { get; set; }
        public int Version { get; set; }
        public int MinAsw { get; set; }
        public int MaxAsw { get; set; }
        public int AntiAir { get; set; }
    }

    /// <summary>
    /// A compact copy of the fields from the kc-web master dataset that the
    /// capability rules need. The dataset is embedded so that the plugin does
    /// not need to read the ING installation directory or the network.
    /// See ALGORITHM_NOTES.md for the source revision and update procedure.
    /// </summary>
    internal static class ShipMasterData
    {
        internal const string DataRevision = "kc-web f4207447fcd628318e59e3cb7b7237cabc0f3344 (2026-12-25)";
        const string ResourceName = "ShipAndFleetAdvancedStatus.ship_master.json";

        static readonly Dictionary<int, ShipMasterEntry> s_Entries = Load();

        internal static int Count
        {
            get { return s_Entries.Count; }
        }

        internal static bool TryGet(int id, out ShipMasterEntry entry)
        {
            return s_Entries.TryGetValue(id, out entry);
        }

        static Dictionary<int, ShipMasterEntry> Load()
        {
            var entries = new Dictionary<int, ShipMasterEntry>();

            try
            {
                var assembly = typeof(ShipMasterData).Assembly;
                using (var stream = assembly.GetManifestResourceStream(ResourceName))
                {
                    if (stream == null)
                    {
                        ShipAndFleetAdvancedStatusLog.Write("Embedded ship master resource not found: " + ResourceName);
                        return entries;
                    }

                    using (var reader = new StreamReader(stream))
                    {
                        var array = JArray.Parse(reader.ReadToEnd());
                        foreach (var token in array)
                        {
                            var obj = token as JObject;
                            if (obj == null)
                                continue;

                            var id = GetInt(obj, "id");
                            if (id <= 0)
                                continue;

                            entries[id] = new ShipMasterEntry
                            {
                                ID = id,
                                Name = GetString(obj, "name"),
                                Type = GetInt(obj, "type"),
                                Type2 = GetInt(obj, "type2"),
                                Version = GetInt(obj, "ver"),
                                MinAsw = GetInt(obj, "min_asw"),
                                MaxAsw = GetInt(obj, "max_asw"),
                                AntiAir = GetInt(obj, "anti_air"),
                            };
                        }
                    }
                }
            }
            catch (Exception exception)
            {
                ShipAndFleetAdvancedStatusLog.Write("Failed to load embedded ship master data: " + exception);
            }

            return entries;
        }

        static int GetInt(JObject obj, string name)
        {
            var token = obj[name];
            if (token == null || token.Type == JTokenType.Null)
                return 0;

            var value = 0;
            int.TryParse(token.ToString(), out value);
            return value;
        }

        static string GetString(JObject obj, string name)
        {
            var token = obj[name];
            return token == null || token.Type == JTokenType.Null ? string.Empty : token.ToString();
        }
    }
}
