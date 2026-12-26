using Sakuno.KanColle.Amatsukaze.Extensibility;
using System;
using System.ComponentModel.Composition;

namespace Sakuno.KanColle.Amatsukaze.Plugin.QuestEnhance
{
    /// <summary>
    /// Legacy ING plugin entry point.
    ///
    /// Automatic full-list replacement: when api_get_member/questlist is
    /// requested with api_tab_id=0, the old quest table is cleared before
    /// ING's parser runs so the full response replaces the list.
    ///
    /// Quest blocking: the Fiddler proxy hook removes configured api_no entries
    /// from every questlist response (game UI and ING both see the filtered
    /// response). The Tools page manages the block list, master switch, and the
    /// manual quest-state reset fallback.
    ///
    /// Quest composition/text display: QuestDisplayService shows first-fleet
    /// composition check icons and applies Kanxy BasicString keyword
    /// replacements to quest descriptions when the corresponding feature
    /// switches are enabled. Both switches default to off.
    /// </summary>
    [PluginExport("QuestEnhance", "yoyokirby", "1.4.3", "BF3EA48F-F5E7-480A-8FFA-9187F728BBA7")]
    [Export(typeof(IToolPane))]
    public sealed class QuestEnhancePlugin : IPlugin, IToolPane
    {
        public string Name
        {
            get { return "任务插件设置"; }
        }

        public Lazy<object> View { get; private set; }

        public QuestEnhancePlugin()
        {
            View = new Lazy<object>(delegate { return new QuestEnhanceToolPane(); });
        }

        public void Initialize()
        {
            try
            {
                // Loads the persistent master switch and blocked-ID list.
                QuestBlockSettings.Instance.GetIDsSnapshot();
            }
            catch (Exception exception)
            {
                QuestEnhanceLog.Write("Quest block settings initialization failed: " + exception);
            }

            try
            {
                QuestListFullSync.Initialize();
            }
            catch (Exception exception)
            {
                QuestEnhanceLog.Write("Full quest-list sync initialization failed: " + exception);
            }

            try
            {
                QuestBlockProxyFilter.Initialize();
            }
            catch (Exception exception)
            {
                QuestEnhanceLog.Write("Quest block proxy initialization failed: " + exception);
            }

            try
            {
                QuestDisplayService.Instance.Initialize();
            }
            catch (Exception exception)
            {
                QuestEnhanceLog.Write("Quest composition/text display initialization failed: " + exception);
            }

            try
            {
                QuestEnhanceRuntimeHook.Instance.Initialize();
            }
            catch (Exception exception)
            {
                QuestEnhanceLog.Write("Quest runtime hook initialization failed: " + exception);
            }

            QuestEnhanceLog.Write("QuestEnhance 1.4.3 initialized.");
        }
    }
}
