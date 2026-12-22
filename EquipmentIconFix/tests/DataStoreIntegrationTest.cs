using Newtonsoft.Json.Linq;
using Sakuno.KanColle.Amatsukaze;
using Sakuno.KanColle.Amatsukaze.Plugin.EquipmentIconFix;
using System;
using System.IO;
using System.Reflection;
using System.Text;

namespace EquipmentIconFixIntegrationTests
{
    /// <summary>
    /// Development test. Requires a copy of the ING v1.17 runtime (or at least
    /// HeavenlyWind.Base + System.Data.SQLite + x64/SQLite.Interop + "Local"
    /// folder) in the same directory as this executable. It initializes the real
    /// DataStore against the copy's Local/DataStore.db and never touches the
    /// production ING directory.
    /// </summary>
    internal static class Program
    {
        static int _failures;

        static void Check(string name, bool condition, string detail = "")
        {
            Console.WriteLine((condition ? "PASS " : "FAIL ") + name +
                              (string.IsNullOrEmpty(detail) ? "" : " :: " + detail));
            if (!condition)
                _failures++;
        }

        static int Main()
        {
            try
            {
                var baseAssembly = typeof(DataStore).Assembly;

                var coreDatabase = baseAssembly.GetType("Sakuno.KanColle.Amatsukaze.CoreDatabase");
                var coreInitialize = coreDatabase.GetMethod("Initialize",
                    BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
                coreInitialize.Invoke(null, null);

                var dataStore = baseAssembly.GetType("Sakuno.KanColle.Amatsukaze.DataStore");
                var dataStoreInitialize = dataStore.GetMethod("Initialize",
                    BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
                dataStoreInitialize.Invoke(null, null);

                DataStoreItem original;
                var originalExists = DataStore.TryGet("equipment_icon", out original);
                Check("original equipment_icon exists", originalExists);
                if (!originalExists)
                    return 2;

                var originalJson = Encoding.UTF8.GetString(original.Content);
                var originalTimestamp = original.Timestamp;
                var originalJObject = JObject.Parse(originalJson);
                Check("original data lacks icon 48", originalJObject["type"]["48"] == null);

                var plugin = new EquipmentIconFixPlugin();
                plugin.Initialize();

                DataStoreItem merged;
                Check("merged item is readable", DataStore.TryGet("equipment_icon", out merged));
                var mergedJObject = JObject.Parse(Encoding.UTF8.GetString(merged.Content));
                Check("SVG icon 48 was added", mergedJObject["type"]["48"] != null);
                Check("base icon 49 exists", mergedJObject["type"]["49"] != null);
                Check("base icon 50 exists", mergedJObject["type"]["50"] != null);
                Check("base icon 55 exists", mergedJObject["type"]["55"] != null);
                Check("merged type count", ((JObject)mergedJObject["type"]).Count >= 53,
                    ((JObject)mergedJObject["type"]).Count.ToString());
                Check("timestamp preserved",
                    merged.Timestamp.HasValue && originalTimestamp.HasValue &&
                    merged.Timestamp.Value.ToUnixTimeSeconds() == originalTimestamp.Value.ToUnixTimeSeconds());

                long? timestamp = originalTimestamp.HasValue
                    ? (long?)originalTimestamp.Value.ToUnixTimeSeconds()
                    : null;

                // Simulate ING's update service overwriting the item with the old
                // server pack. The plugin's DataStore.Updated handler should merge
                // the SVG icons back without a restart.
                DataStore.Set("equipment_icon", Encoding.UTF8.GetBytes(originalJson), timestamp);

                DataStoreItem afterOverwrite;
                Check("item readable after simulated upstream overwrite",
                    DataStore.TryGet("equipment_icon", out afterOverwrite));
                var afterOverwriteJObject = JObject.Parse(Encoding.UTF8.GetString(afterOverwrite.Content));
                Check("SVG icon 48 re-added after upstream overwrite",
                    afterOverwriteJObject["type"]["48"] != null);
                Check("base icon 49 still exists after upstream overwrite",
                    afterOverwriteJObject["type"]["49"] != null);

                var logPath = Path.Combine(
                    Path.GetDirectoryName(typeof(EquipmentIconFixPlugin).Assembly.Location), "iconfix.log");
                Check("log file exists", File.Exists(logPath), logPath);
                if (File.Exists(logPath))
                {
                    var log = File.ReadAllText(logPath);
                    Check("log contains SVG success", log.Contains("48.svg -> icon 48: OK"));
                }

                Console.WriteLine("failures=" + _failures);
                return _failures == 0 ? 0 : 1;
            }
            catch (Exception exception)
            {
                Console.WriteLine("EXCEPTION: " + exception);
                return 2;
            }
        }
    }
}
