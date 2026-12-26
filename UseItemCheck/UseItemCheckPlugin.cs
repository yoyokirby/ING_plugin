using Sakuno.KanColle.Amatsukaze.Extensibility;
using System;
using System.ComponentModel.Composition;

namespace Sakuno.KanColle.Amatsukaze.Plugin.UseItemCheck
{
    [PluginExport("UseItemCheck", "yoyokirby", "1.1.1", "D9B1087C-DD6D-4D40-82B9-30AEBADBC81B")]
    [Export(typeof(IToolPane))]
    public sealed class UseItemCheckPlugin : IPlugin, IToolPane
    {
        public string Name
        {
            get { return "道具一览"; }
        }

        public Lazy<object> View { get; private set; }

        public UseItemCheckPlugin()
        {
            View = new Lazy<object>(() => new UseItemCheckToolPane());
        }

        public void Initialize()
        {
            UseItemCheckLog.Write("UseItemCheck 1.1.1 initialized.");
        }
    }
}
