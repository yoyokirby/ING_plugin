using System;
using System.Text;

namespace Sakuno.KanColle.Amatsukaze.Plugin.QuestEnhance
{
    /// <summary>
    /// Persistent switches for the optional quest display features. Both
    /// features are off by default so updating the plugin does not change the
    /// player's quest display until they explicitly enable them.
    /// </summary>
    internal sealed class QuestFeatureSettings
    {
        internal const string TextReplacementStoreKey = "questenhance.features.textreplacement";
        internal const string FleetCheckStoreKey = "questenhance.features.fleetcheck";

        static readonly object InstanceLock = new object();
        static QuestFeatureSettings s_Instance;

        readonly object _sync = new object();
        bool _textReplacementEnabled;
        bool _fleetCheckEnabled;

        internal static QuestFeatureSettings Instance
        {
            get
            {
                lock (InstanceLock)
                {
                    if (s_Instance == null)
                        s_Instance = new QuestFeatureSettings();
                    return s_Instance;
                }
            }
        }

        QuestFeatureSettings()
        {
            Load();
        }

        internal bool TextReplacementEnabled
        {
            get
            {
                lock (_sync)
                    return _textReplacementEnabled;
            }
        }

        internal bool FleetCheckEnabled
        {
            get
            {
                lock (_sync)
                    return _fleetCheckEnabled;
            }
        }

        internal bool SetTextReplacementEnabled(bool enabled)
        {
            lock (_sync)
            {
                if (_textReplacementEnabled == enabled)
                    return false;
                _textReplacementEnabled = enabled;
            }

            Save(TextReplacementStoreKey, enabled);
            QuestEnhanceLog.Write("Quest text replacement " + (enabled ? "enabled." : "disabled."));
            return true;
        }

        internal bool SetFleetCheckEnabled(bool enabled)
        {
            lock (_sync)
            {
                if (_fleetCheckEnabled == enabled)
                    return false;
                _fleetCheckEnabled = enabled;
            }

            Save(FleetCheckStoreKey, enabled);
            QuestEnhanceLog.Write("Quest fleet check " + (enabled ? "enabled." : "disabled."));
            return true;
        }

        void Load()
        {
            try
            {
                byte[] content;
                if (DataStore.TryGet(TextReplacementStoreKey, out content) && content != null)
                    _textReplacementEnabled = ParseEnabled(Encoding.UTF8.GetString(content).Trim());

                if (DataStore.TryGet(FleetCheckStoreKey, out content) && content != null)
                    _fleetCheckEnabled = ParseEnabled(Encoding.UTF8.GetString(content).Trim());
            }
            catch (Exception exception)
            {
                QuestEnhanceLog.Write("Loading quest feature settings failed: " + exception.Message);
            }

            QuestEnhanceLog.Write(
                "Loaded quest feature settings: textReplacement=" +
                (_textReplacementEnabled ? "true" : "false") +
                ", fleetCheck=" + (_fleetCheckEnabled ? "true" : "false"));
        }

        static void Save(string key, bool enabled)
        {
            try
            {
                DataStore.Set(key, enabled ? "true" : "false");
            }
            catch (Exception exception)
            {
                QuestEnhanceLog.Write("Saving quest feature setting failed (" + key + "): " + exception.Message);
            }
        }

        internal static bool ParseEnabled(string value)
        {
            return string.Equals(value, "true", StringComparison.OrdinalIgnoreCase) ||
                   value == "1" ||
                   string.Equals(value, "on", StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(value, "yes", StringComparison.OrdinalIgnoreCase);
        }
    }
}
