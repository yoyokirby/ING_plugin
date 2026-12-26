using Sakuno.KanColle.Amatsukaze.Extensibility;
using System;
using System.ComponentModel.Composition;

namespace Sakuno.KanColle.Amatsukaze.Plugin.ExpeditionCheck
{
    [PluginExport("ExpeditionCheck", "yoyokirby", "1.0.4", "CB092677-97FF-4265-8E3A-E3DC5B79BCFD")]
    [Export(typeof(IToolPane))]
    public sealed class ExpeditionCheckPlugin : IPlugin, IToolPane
    {
        public string Name
        {
            get { return "远征检查"; }
        }

        public Lazy<object> View { get; private set; }

        public ExpeditionCheckPlugin()
        {
            View = new Lazy<object>(() => new ExpeditionCheckToolPane());
        }

        public void Initialize()
        {
            ExpeditionCheckLog.Write("ExpeditionCheck 1.0.4 initialized.");
        }
    }
}
