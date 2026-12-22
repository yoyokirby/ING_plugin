using Newtonsoft.Json.Linq;
using Sakuno.KanColle.Amatsukaze.Extensibility;
using System;
using System.Collections.Generic;
using System.ComponentModel.Composition;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;

namespace Sakuno.KanColle.Amatsukaze.Plugin.EquipmentIconFix
{
    /// <summary>
    /// ING (legacy branch, generation 1) plugin that fills/overrides equipment
    /// icon templates in DataStore's "equipment_icon" item.
    ///
    /// ING's EquipmentIcon control reads that item on startup and whenever
    /// DataStore raises the "equipment_icon" update event. Any missing icon type
    /// id falls back to a "?" template. This plugin merges:
    ///   - an embedded snapshot of ING's official icon data (fills gaps only),
    ///   - an optional extra JSON pack next to the plugin,
    ///   - SVG files in the icons folder (converted to WPF XAML templates).
    /// </summary>
    [PluginExport("EquipmentIconFix", "yoyokirby", "1.2.0", "E1F70F80-D777-4A79-AF8B-8A82005F3BD7")]
    [Export(typeof(IToolPane))]
    public sealed class EquipmentIconFixPlugin : IPlugin, IToolPane
    {
        const string DataStoreKey = "equipment_icon";
        const string BaseResourceSuffix = "equipment_icon_base.json";
        const string ExtraFileName = "equipment_icon_extra.json";
        const string IconsDirectoryName = "icons";
        const string VariantsDirectoryName = "variants";
        const string WaterBomberVariantFileName = "10-11水爆.svg";
        const string DepthChargeVariantFileName = "17-2爆雷.svg";
        const int SeaplaneIconId = 10;
        const int DepthChargeIconId = 17;
        const string LogFileName = "iconfix.log";

        // api_type[3] == 17 is shared by depth-charge projectors and depth
        // charges; the game data cannot distinguish them. These master ids are
        // the depth charges that should use 17-2爆雷.svg.
        static readonly int[] DepthChargeEquipmentIds = { 226, 227, 378, 439, 488 };

        static readonly object InitializeLock = new object();
        static readonly object ApplyLock = new object();
        static readonly object LogLock = new object();
        static bool _initialized;
        static volatile bool _applying;

        static string _logPath;
        static string _dataDirectory;
        static JObject _basePack;
        static JObject _extraPack;
        static Dictionary<int, string> _svgTemplates = new Dictionary<int, string>();
        static string _waterBomberVariantTemplate;
        static string _depthChargeVariantTemplate;

        public string Name
        {
            get { return "装备图标对比"; }
        }

        public Lazy<object> View { get; private set; }

        public EquipmentIconFixPlugin()
        {
            View = new Lazy<object>(CreateComparisonView);
        }

        static object CreateComparisonView()
        {
            try
            {
                return new IconComparePane(
                    GetOriginalPackForComparison(),
                    GetCurrentPackForComparison());
            }
            catch (Exception exception)
            {
                Log("Failed to create the icon comparison view: " + exception);
                return new IconComparePane(new JObject(), new JObject());
            }
        }

        static JObject GetOriginalPackForComparison()
        {
            return _basePack == null ? new JObject() : (JObject)_basePack.DeepClone();
        }

        static JObject GetCurrentPackForComparison()
        {
            lock (ApplyLock)
            {
                return BuildMergedPack(new JObject(), null);
            }
        }

        public void Initialize()
        {
            lock (InitializeLock)
            {
                if (_initialized)
                    return;

                _initialized = true;
            }

            try
            {
                var assembly = typeof(EquipmentIconFixPlugin).Assembly;
                var assemblyDirectory = Path.GetDirectoryName(assembly.Location);

                if (string.IsNullOrEmpty(assemblyDirectory))
                {
                    Trace.WriteLine("[EquipmentIconFix] Cannot determine the plugin directory.");
                    return;
                }

                _dataDirectory = FindDataDirectory(assemblyDirectory);
                _logPath = Path.Combine(_dataDirectory ?? assemblyDirectory, LogFileName);

                Log("=== ING EquipmentIconFix 1.2.0 ===");
                Log("plugin directory: " + assemblyDirectory);
                Log("data directory: " + (_dataDirectory ?? "(not found; only the embedded base pack is used)"));

                LoadBasePack(assembly);
                LoadExtraPack();
                LoadSvgIcons();
                LoadVariantIcons();
            }
            catch (Exception exception)
            {
                Log("Failed while loading icon resources: " + exception);
            }

            try
            {
                DataStore.Updated += OnDataStoreUpdated;
            }
            catch (Exception exception)
            {
                Log("Failed to subscribe to DataStore.Updated: " + exception);
            }

            try
            {
                ApplyToDataStore("startup");
            }
            catch (Exception exception)
            {
                Log("Failed to apply icon data: " + exception);
            }
        }

        static string FindDataDirectory(string assemblyDirectory)
        {
            var candidates = new[]
            {
                assemblyDirectory,
                Path.Combine(assemblyDirectory, "EquipmentIconFix"),
                Path.Combine(assemblyDirectory, "EquipmentIconFixData")
            };

            foreach (var candidate in candidates)
            {
                var icons = Path.Combine(candidate, IconsDirectoryName);
                var variants = Path.Combine(candidate, VariantsDirectoryName);
                if (Directory.Exists(icons) || Directory.Exists(variants) ||
                    File.Exists(Path.Combine(candidate, ExtraFileName)))
                    return candidate;
            }

            return null;
        }

        static void LoadBasePack(Assembly assembly)
        {
            try
            {
                var resourceName = assembly.GetManifestResourceNames()
                    .FirstOrDefault(r => r.EndsWith(BaseResourceSuffix, StringComparison.OrdinalIgnoreCase));

                if (resourceName == null)
                {
                    Log("Embedded base pack was not found in the plugin assembly.");
                    return;
                }

                using (var stream = assembly.GetManifestResourceStream(resourceName))
                {
                    if (stream == null)
                    {
                        Log("Embedded base pack stream is null.");
                        return;
                    }

                    using (var reader = new StreamReader(stream, Encoding.UTF8, true))
                        _basePack = JObject.Parse(reader.ReadToEnd());
                }

                var types = _basePack["type"] as JObject;
                Log("embedded base pack loaded: " + (types == null ? 0 : types.Count) + " icon types.");
            }
            catch (Exception exception)
            {
                Log("Failed to load the embedded base pack: " + exception);
            }
        }

        static void LoadExtraPack()
        {
            if (_dataDirectory == null)
                return;

            var path = Path.Combine(_dataDirectory, ExtraFileName);
            if (!File.Exists(path))
                return;

            try
            {
                _extraPack = JObject.Parse(File.ReadAllText(path, Encoding.UTF8));
                var types = _extraPack["type"] as JObject;
                Log("extra JSON pack loaded: " + path + " (" +
                    (types == null ? 0 : types.Count) + " icon types)");
            }
            catch (Exception exception)
            {
                Log("Failed to load extra JSON pack '" + path + "': " + exception.Message);
            }
        }

        static void LoadSvgIcons()
        {
            if (_dataDirectory == null)
                return;

            var iconsDirectory = Path.Combine(_dataDirectory, IconsDirectoryName);
            if (!Directory.Exists(iconsDirectory))
            {
                Log("icons directory not found: " + iconsDirectory);
                return;
            }

            var files = Directory.GetFiles(iconsDirectory)
                .Where(f => string.Equals(Path.GetExtension(f), ".svg", StringComparison.OrdinalIgnoreCase))
                .OrderBy(f => f, StringComparer.OrdinalIgnoreCase)
                .ToArray();

            if (files.Length == 0)
            {
                Log("icons directory is empty: " + iconsDirectory);
                return;
            }

            foreach (var file in files)
            {
                var fileName = Path.GetFileName(file);
                int iconId;
                if (!TryGetIconId(fileName, out iconId))
                {
                    Log(fileName + ": skipped because the file name does not start with an icon id.");
                    continue;
                }

                if (_svgTemplates.ContainsKey(iconId))
                {
                    Log(fileName + ": skipped because icon " + iconId + " was already supplied by another SVG.");
                    continue;
                }

                try
                {
                    var svg = File.ReadAllText(file, Encoding.UTF8);
                    var result = SvgIconConverter.Convert(svg);
                    foreach (var warning in result.Warnings)
                        Log(fileName + ": warning: " + warning);

                    if (!result.Success)
                    {
                        Log(fileName + " -> icon " + iconId + ": FAILED: " + result.Error);
                        continue;
                    }

                    _svgTemplates.Add(iconId, result.Template);
                    Log(fileName + " -> icon " + iconId + ": OK (" + result.PathCount + " paths)");
                }
                catch (Exception exception)
                {
                    Log(fileName + " -> icon " + iconId + ": FAILED: " + exception.Message);
                }
            }

            Log("SVG icons ready: " + _svgTemplates.Count);
        }

        static void LoadVariantIcons()
        {
            if (_dataDirectory == null)
                return;

            var variantsDirectory = Path.Combine(_dataDirectory, VariantsDirectoryName);
            if (!Directory.Exists(variantsDirectory))
            {
                Log("variants directory not found: " + variantsDirectory);
                return;
            }

            _waterBomberVariantTemplate = LoadVariantTemplate(variantsDirectory, WaterBomberVariantFileName);
            _depthChargeVariantTemplate = LoadVariantTemplate(variantsDirectory, DepthChargeVariantFileName);

            if (_waterBomberVariantTemplate != null)
                Log("special icon rule: icon 10 + api3=SeaplaneBomber -> water bomber variant");
            if (_depthChargeVariantTemplate != null)
                Log("special icon rule: icon 17 + master id 226/227/378/439/488 -> depth charge variant");
        }

        static string LoadVariantTemplate(string variantsDirectory, string fileName)
        {
            var path = Path.Combine(variantsDirectory, fileName);
            if (!File.Exists(path))
            {
                Log("variant SVG not found: " + path);
                return null;
            }

            try
            {
                var svg = File.ReadAllText(path, Encoding.UTF8);
                var result = SvgIconConverter.Convert(svg);
                foreach (var warning in result.Warnings)
                    Log("variants\\" + fileName + ": warning: " + warning);

                if (!result.Success)
                {
                    Log("variants\\" + fileName + ": FAILED: " + result.Error);
                    return null;
                }

                Log("variants\\" + fileName + ": OK (" + result.PathCount + " paths)");
                return result.Template;
            }
            catch (Exception exception)
            {
                Log("variants\\" + fileName + ": FAILED: " + exception.Message);
                return null;
            }
        }

        static JObject BuildMergedPack(JObject current, IList<string> messages)
        {
            var merged = IconPackMerger.Merge(current, _basePack, _extraPack, _svgTemplates, messages);
            ApplySpecialIconVariants(merged);
            return merged;
        }

        static void ApplySpecialIconVariants(JObject pack)
        {
            var types = pack == null ? null : pack["type"] as JObject;
            if (types == null)
                return;

            if (!string.IsNullOrEmpty(_waterBomberVariantTemplate))
                ApplyVariant(types, SeaplaneIconId, _waterBomberVariantTemplate, true);

            if (!string.IsNullOrEmpty(_depthChargeVariantTemplate))
                ApplyVariant(types, DepthChargeIconId, _depthChargeVariantTemplate, false);
        }

        static void ApplyVariant(JObject types, int iconId, string variantTemplate, bool waterBomber)
        {
            var property = types.Property(iconId.ToString(CultureInfo.InvariantCulture));
            if (property == null || property.Value.Type != JTokenType.String)
                return;

            var currentTemplate = (string)property.Value;
            if (string.IsNullOrEmpty(currentTemplate))
                return;

            // A previous startup may already have wrapped this icon with the
            // variant selector. Recover its original default visual instead of
            // nesting another wrapper every time.
            var defaultTemplate = EquipmentIconVariantTemplateBuilder.ExtractDefaultTemplate(currentTemplate);
            if (defaultTemplate == null)
                defaultTemplate = currentTemplate;
            if (string.IsNullOrEmpty(defaultTemplate))
                return;

            property.Value = waterBomber
                ? EquipmentIconVariantTemplateBuilder.BuildWaterBomber(defaultTemplate, variantTemplate)
                : EquipmentIconVariantTemplateBuilder.BuildDepthCharge(defaultTemplate, variantTemplate, DepthChargeEquipmentIds);
        }

        static bool TryGetIconId(string fileName, out int iconId)
        {
            iconId = 0;
            var stem = Path.GetFileNameWithoutExtension(fileName);
            var length = 0;
            while (length < stem.Length && char.IsDigit(stem[length]))
                length++;

            if (length == 0)
                return false;

            if (!int.TryParse(stem.Substring(0, length), NumberStyles.None,
                    CultureInfo.InvariantCulture, out iconId))
                return false;

            return iconId > 0;
        }

        static void OnDataStoreUpdated(string name)
        {
            if (!string.Equals(name, DataStoreKey, StringComparison.OrdinalIgnoreCase))
                return;

            if (_applying)
                return;

            try
            {
                ApplyToDataStore("DataStore was updated");
            }
            catch (Exception exception)
            {
                Log("Failed to re-apply icon data after a DataStore update: " + exception);
            }
        }

        static void ApplyToDataStore(string reason)
        {
            lock (ApplyLock)
            {
                if (_applying)
                    return;

                DataStoreItem item;
                var hasItem = false;
                try
                {
                    hasItem = DataStore.TryGet(DataStoreKey, out item);
                }
                catch (Exception exception)
                {
                    Log("Cannot read DataStore item '" + DataStoreKey + "': " + exception.Message);
                    return;
                }

                JObject current = null;
                string currentText = null;
                if (hasItem && item.Content != null && item.Content.Length > 0)
                {
                    currentText = Encoding.UTF8.GetString(item.Content);
                    try
                    {
                        current = JObject.Parse(currentText);
                    }
                    catch (Exception exception)
                    {
                        Log("Existing equipment_icon JSON is invalid; it will be rebuilt: " + exception.Message);
                        currentText = null;
                    }
                }

                var messages = new List<string>();
                var merged = BuildMergedPack(current, messages);
                var mergedText = merged.ToString(Newtonsoft.Json.Formatting.None);

                foreach (var message in messages)
                    Log(message);

                if (currentText != null && string.Equals(currentText, mergedText, StringComparison.Ordinal))
                {
                    if (string.Equals(reason, "startup", StringComparison.Ordinal))
                        Log("equipment_icon is already up to date (" + GetTypeCount(merged) + " types).");
                    return;
                }

                long? timestamp = null;
                if (hasItem && item.Timestamp.HasValue)
                    timestamp = item.Timestamp.Value.ToUnixTimeSeconds();

                _applying = true;
                try
                {
                    DataStore.Set(DataStoreKey, Encoding.UTF8.GetBytes(mergedText), timestamp);
                }
                finally
                {
                    _applying = false;
                }

                Log("applied " + GetTypeCount(merged) + " icon types (" + reason + ").");
            }
        }

        static int GetTypeCount(JObject data)
        {
            var types = data["type"] as JObject;
            return types == null ? 0 : types.Count;
        }

        static void Log(string message)
        {
            var line = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture) +
                       " " + message;

            Trace.WriteLine("[EquipmentIconFix] " + message);

            if (string.IsNullOrEmpty(_logPath))
                return;

            try
            {
                lock (LogLock)
                {
                    File.AppendAllText(_logPath, line + Environment.NewLine, Encoding.UTF8);
                }
            }
            catch
            {
                // Logging must never break the plugin or ING.
            }
        }
    }
}
