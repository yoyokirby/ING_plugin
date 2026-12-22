using Sakuno.KanColle.Amatsukaze.Extensibility;
using System;
using System.ComponentModel.Composition;

namespace Sakuno.KanColle.Amatsukaze.Plugin.TabLayout
{
    /// <summary>
    /// Legacy ING plugin entry point for the TabLayout feature set.
    /// </summary>
    [PluginExport("TabLayout", "yoyokirby", "1.1.0", "B50D25CC-5E4F-497E-96C6-FAF40C84F051")]
    [Export(typeof(IToolPane))]
    public sealed class TabLayoutPlugin : IPlugin, IToolPane
    {
        public string Name
        {
            get { return "TabLayout"; }
        }

        public Lazy<object> View { get; private set; }

        public TabLayoutPlugin()
        {
            View = new Lazy<object>(() => new TabLayoutToolPane());
        }

        public void Initialize()
        {
            try
            {
                SortieTabLayoutController.Instance.Initialize();
            }
            catch (Exception exception)
            {
                TabLayoutLog.Write("Sortie tab content layout initialization failed: " + exception);
            }

            try
            {
                SortieTabDockController.Instance.Initialize();
            }
            catch (Exception exception)
            {
                TabLayoutLog.Write("Sortie tab dock initialization failed: " + exception);
            }

            TabLayoutLog.Write("TabLayout 1.1.0 initialized.");
        }
    }
}
