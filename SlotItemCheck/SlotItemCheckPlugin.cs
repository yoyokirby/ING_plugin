using Sakuno.KanColle.Amatsukaze.Extensibility;
using System;
using System.ComponentModel.Composition;

namespace Sakuno.KanColle.Amatsukaze.Plugin.SlotItemCheck
{
    [PluginExport("SlotItemCheck", "yoyokirby", "1.0.3", "875DDF35-3600-411E-8C42-C2130D58CF4D")]
    [Export(typeof(IToolPane))]
    public sealed class SlotItemCheckPlugin : IPlugin, IToolPane
    {
        public string Name
        {
            get { return "装备数量检查"; }
        }

        public Lazy<object> View { get; private set; }

        public SlotItemCheckPlugin()
        {
            View = new Lazy<object>(() => new SlotItemCheckToolPane());
        }

        public void Initialize()
        {
            SlotItemCheckLog.Write("SlotItemCheck 1.0.3 initialized.");
        }
    }
}
