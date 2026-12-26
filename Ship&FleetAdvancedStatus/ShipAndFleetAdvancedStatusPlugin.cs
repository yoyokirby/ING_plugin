using Sakuno.KanColle.Amatsukaze.Extensibility;
using System;
using System.ComponentModel.Composition;

namespace Sakuno.KanColle.Amatsukaze.Plugin.ShipAndFleetAdvancedStatus
{
    /// <summary>
    /// Shows opening ASW / anti-air cut-in / anti-air rocket barrage capability
    /// icons in the fleet detail ship rows, plus the optional fleet-level
    /// contact, night scout, anti-air cut-in, smoke and transport-power modules.
    /// Each display item can be disabled from the Tools -> 更多参数 page.
    /// </summary>
    [PluginExport("Ship&FleetAdvancedStatus", "yoyokirby", "1.3.1", "8B947EE1-3496-4925-9CCD-74A5C8F9E47F")]
    [Export(typeof(IToolPane))]
    public sealed class ShipAndFleetAdvancedStatusPlugin : IPlugin, IToolPane
    {
        static readonly object InitializeLock = new object();
        static bool s_Initialized;

        public string Name
        {
            get { return "更多参数"; }
        }

        public Lazy<object> View { get; private set; }

        public ShipAndFleetAdvancedStatusPlugin()
        {
            View = new Lazy<object>(delegate { return new ShipAndFleetAdvancedStatusToolPane(); });
        }

        public void Initialize()
        {
            lock (InitializeLock)
            {
                if (s_Initialized)
                    return;

                s_Initialized = true;
            }

            ShipAndFleetAdvancedStatusLog.Write(
                "Ship&FleetAdvancedStatus 1.3.1 initialized. kc-web data revision: " + ShipMasterData.DataRevision);

            try
            {
                FleetCapabilityController.Instance.Initialize();
            }
            catch (Exception exception)
            {
                ShipAndFleetAdvancedStatusLog.Write("ShipAndFleetAdvancedStatus initialization failed: " + exception);
            }
        }
    }
}
