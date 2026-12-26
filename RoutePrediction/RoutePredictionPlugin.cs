using Sakuno.KanColle.Amatsukaze.Extensibility;
using System;
using System.ComponentModel.Composition;

namespace Sakuno.KanColle.Amatsukaze.Plugin.RoutePrediction
{
    [PluginExport("RoutePrediction", "yoyokirby", "1.0.2", "2C53FDAE-13CF-4148-80D1-457B4A833C53")]
    [Export(typeof(IToolPane))]
    public sealed class RoutePredictionPlugin : IPlugin, IToolPane
    {
        public string Name
        {
            get { return "航线预测"; }
        }

        public Lazy<object> View { get; private set; }

        public RoutePredictionPlugin()
        {
            View = new Lazy<object>(() => new RoutePredictionToolPane());
        }

        public void Initialize()
        {
            RoutePredictionLog.Write("RoutePrediction 1.0.2 initialized.");
        }
    }
}
