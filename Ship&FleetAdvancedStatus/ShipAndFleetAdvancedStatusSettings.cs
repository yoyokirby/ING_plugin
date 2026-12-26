using System;
using System.Collections.Generic;
using System.Text;

namespace Sakuno.KanColle.Amatsukaze.Plugin.ShipAndFleetAdvancedStatus
{
    internal enum ShipCapabilityDisplayItem
    {
        OpeningAsw,
        AntiAirCutIn,
        RocketBarrage,
        Range,
        ContactRate,
        NightContactRate,
        FleetAntiAirCutIn,
        Smoke,
        TransportPower,
        TransportPowerVehicle,
    }

    /// <summary>
    /// Persistent visibility switches for every ShipAndFleetAdvancedStatus display item.
    /// Every switch defaults to enabled; a missing DataStore entry means on.
    /// </summary>
    internal sealed class ShipAndFleetAdvancedStatusSettings
    {
        const string StoreKeyPrefix = "shipandfleetadvancedstatus.display.";
        const string LegacyStoreKeyPrefix = "shipcapabilities.display.";

        internal static readonly ShipCapabilityDisplayItem[] AllItems =
        {
            ShipCapabilityDisplayItem.OpeningAsw,
            ShipCapabilityDisplayItem.AntiAirCutIn,
            ShipCapabilityDisplayItem.RocketBarrage,
            ShipCapabilityDisplayItem.Range,
            ShipCapabilityDisplayItem.ContactRate,
            ShipCapabilityDisplayItem.NightContactRate,
            ShipCapabilityDisplayItem.FleetAntiAirCutIn,
            ShipCapabilityDisplayItem.Smoke,
            ShipCapabilityDisplayItem.TransportPower,
            ShipCapabilityDisplayItem.TransportPowerVehicle,
        };

        static readonly object InstanceLock = new object();
        static ShipAndFleetAdvancedStatusSettings s_Instance;

        readonly object _sync = new object();
        readonly Dictionary<ShipCapabilityDisplayItem, bool> _enabled =
            new Dictionary<ShipCapabilityDisplayItem, bool>();

        internal static ShipAndFleetAdvancedStatusSettings Instance
        {
            get
            {
                lock (InstanceLock)
                {
                    if (s_Instance == null)
                        s_Instance = new ShipAndFleetAdvancedStatusSettings();
                    return s_Instance;
                }
            }
        }

        ShipAndFleetAdvancedStatusSettings()
        {
            Load();
        }

        internal bool IsEnabled(ShipCapabilityDisplayItem item)
        {
            lock (_sync)
            {
                bool enabled;
                if (_enabled.TryGetValue(item, out enabled))
                    return enabled;
                return true;
            }
        }

        internal bool SetEnabled(ShipCapabilityDisplayItem item, bool enabled)
        {
            lock (_sync)
            {
                bool current;
                if (_enabled.TryGetValue(item, out current) && current == enabled)
                    return false;
                _enabled[item] = enabled;
            }

            try
            {
                DataStore.Set(GetStoreKey(item), enabled ? "true" : "false");
            }
            catch (Exception exception)
            {
                ShipAndFleetAdvancedStatusLog.Write("Saving display setting failed (" + GetStoreKey(item) + "): " + exception.Message);
            }

            ShipAndFleetAdvancedStatusLog.Write(
                "Display item " + GetDisplayName(item) + " " + (enabled ? "enabled." : "disabled."));
            return true;
        }

        void Load()
        {
            lock (_sync)
            {
                for (var i = 0; i < AllItems.Length; i++)
                    _enabled[AllItems[i]] = true;
            }

            try
            {
                for (var i = 0; i < AllItems.Length; i++)
                {
                    byte[] content;
                    if (DataStore.TryGet(GetStoreKey(AllItems[i]), out content) && content != null)
                    {
                        lock (_sync)
                            _enabled[AllItems[i]] = ParseEnabled(Encoding.UTF8.GetString(content).Trim());
                    }
                    else if (DataStore.TryGet(GetLegacyStoreKey(AllItems[i]), out content) && content != null)
                    {
                        lock (_sync)
                            _enabled[AllItems[i]] = ParseEnabled(Encoding.UTF8.GetString(content).Trim());
                    }
                }
            }
            catch (Exception exception)
            {
                ShipAndFleetAdvancedStatusLog.Write("Loading display settings failed: " + exception.Message);
            }

            var builder = new StringBuilder();
            for (var i = 0; i < AllItems.Length; i++)
            {
                if (i > 0)
                    builder.Append(", ");
                builder.Append(GetDisplayName(AllItems[i])).Append('=');
                builder.Append(IsEnabled(AllItems[i]) ? "true" : "false");
            }
            ShipAndFleetAdvancedStatusLog.Write("Loaded display settings: " + builder);
        }

        internal static string GetLegacyStoreKey(ShipCapabilityDisplayItem item)
        {
            return LegacyStoreKeyPrefix + GetStoreKey(item).Substring(StoreKeyPrefix.Length);
        }

        internal static string GetStoreKey(ShipCapabilityDisplayItem item)
        {
            switch (item)
            {
                case ShipCapabilityDisplayItem.OpeningAsw:
                    return StoreKeyPrefix + "openingasw";
                case ShipCapabilityDisplayItem.AntiAirCutIn:
                    return StoreKeyPrefix + "antiaircutin";
                case ShipCapabilityDisplayItem.RocketBarrage:
                    return StoreKeyPrefix + "rocketbarrage";
                case ShipCapabilityDisplayItem.Range:
                    return StoreKeyPrefix + "range";
                case ShipCapabilityDisplayItem.ContactRate:
                    return StoreKeyPrefix + "contact";
                case ShipCapabilityDisplayItem.NightContactRate:
                    return StoreKeyPrefix + "night";
                case ShipCapabilityDisplayItem.FleetAntiAirCutIn:
                    return StoreKeyPrefix + "fleetantiair";
                case ShipCapabilityDisplayItem.Smoke:
                    return StoreKeyPrefix + "smoke";
                case ShipCapabilityDisplayItem.TransportPower:
                    return StoreKeyPrefix + "tp";
                case ShipCapabilityDisplayItem.TransportPowerVehicle:
                    return StoreKeyPrefix + "tp2";
                default:
                    return StoreKeyPrefix + "unknown";
            }
        }

        internal static string GetDisplayName(ShipCapabilityDisplayItem item)
        {
            switch (item)
            {
                case ShipCapabilityDisplayItem.OpeningAsw:
                    return "先制对潜图标";
                case ShipCapabilityDisplayItem.AntiAirCutIn:
                    return "对空CI图标";
                case ShipCapabilityDisplayItem.RocketBarrage:
                    return "对空喷进弹幕图标";
                case ShipCapabilityDisplayItem.Range:
                    return "射程";
                case ShipCapabilityDisplayItem.ContactRate:
                    return "触接率";
                case ShipCapabilityDisplayItem.NightContactRate:
                    return "夜侦率";
                case ShipCapabilityDisplayItem.FleetAntiAirCutIn:
                    return "舰队对空CI";
                case ShipCapabilityDisplayItem.Smoke:
                    return "烟幕";
                case ShipCapabilityDisplayItem.TransportPower:
                    return "TP";
                case ShipCapabilityDisplayItem.TransportPowerVehicle:
                    return "TP(战车)";
                default:
                    return item.ToString();
            }
        }

        static bool ParseEnabled(string value)
        {
            return string.Equals(value, "true", StringComparison.OrdinalIgnoreCase) ||
                   value == "1" ||
                   string.Equals(value, "on", StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(value, "yes", StringComparison.OrdinalIgnoreCase);
        }
    }
}
