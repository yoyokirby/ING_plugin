using Sakuno.KanColle.Amatsukaze.Extensibility;
using System;

namespace Sakuno.KanColle.Amatsukaze.Plugin.NosakiAlarm
{
    [PluginExport("NosakiAlarm", "yoyokirby", "1.0.2", "E1E82929-003B-4B79-87E2-BE3A6534C194")]
    public sealed class NosakiAlarmPlugin : IPlugin
    {
        public void Initialize()
        {
            NosakiAlarmLog.Write("NosakiAlarm 1.0.2 initializing.");
            NosakiOverviewController.Instance.Initialize();
        }
    }
}
