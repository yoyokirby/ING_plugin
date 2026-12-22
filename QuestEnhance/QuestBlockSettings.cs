using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Sakuno.KanColle.Amatsukaze.Plugin.QuestEnhance
{
    /// <summary>
    /// Persistent settings for hiding configured quest api_no values.
    /// Stored in ING's DataStore so the block list and master switch survive
    /// restarts. Fiddler callbacks read snapshots under the same lock; the WPF
    /// settings page writes from the UI thread.
    /// </summary>
    internal sealed class QuestBlockSettings
    {
        const string EnabledStoreKey = "questenhance.block.enabled";
        const string IDsStoreKey = "questenhance.block.ids";

        static readonly object InstanceLock = new object();
        static QuestBlockSettings s_Instance;

        readonly object _sync = new object();
        readonly SortedSet<int> _ids = new SortedSet<int>();
        bool _enabled;

        internal static QuestBlockSettings Instance
        {
            get
            {
                lock (InstanceLock)
                {
                    if (s_Instance == null)
                        s_Instance = new QuestBlockSettings();

                    return s_Instance;
                }
            }
        }

        QuestBlockSettings()
        {
            Load();
        }

        internal bool IsEnabled
        {
            get
            {
                lock (_sync)
                    return _enabled;
            }
        }

        internal bool IsFilterActive
        {
            get
            {
                lock (_sync)
                    return _enabled && _ids.Count > 0;
            }
        }

        internal int Count
        {
            get
            {
                lock (_sync)
                    return _ids.Count;
            }
        }

        internal int[] GetIDsSnapshot()
        {
            lock (_sync)
                return new List<int>(_ids).ToArray();
        }

        internal bool Contains(int id)
        {
            lock (_sync)
                return _ids.Contains(id);
        }

        internal bool SetEnabled(bool enabled)
        {
            lock (_sync)
            {
                if (_enabled == enabled)
                    return false;

                _enabled = enabled;
            }

            SaveEnabled(enabled);
            QuestEnhanceLog.Write("Quest blocking " + (enabled ? "enabled." : "disabled."));
            return true;
        }

        internal bool Add(int id)
        {
            if (id <= 0)
                return false;

            lock (_sync)
            {
                if (!_ids.Add(id))
                    return false;
            }

            SaveIDs();
            QuestEnhanceLog.Write("Added blocked quest ID " + id.ToString(CultureInfo.InvariantCulture) + ".");
            return true;
        }

        internal bool Remove(int id)
        {
            lock (_sync)
            {
                if (!_ids.Remove(id))
                    return false;
            }

            SaveIDs();
            QuestEnhanceLog.Write("Removed blocked quest ID " + id.ToString(CultureInfo.InvariantCulture) + ".");
            return true;
        }

        void Load()
        {
            try
            {
                byte[] content;
                if (DataStore.TryGet(EnabledStoreKey, out content) && content != null)
                    _enabled = ParseEnabled(Encoding.UTF8.GetString(content).Trim());

                if (DataStore.TryGet(IDsStoreKey, out content) && content != null)
                {
                    foreach (var id in ParseIDs(Encoding.UTF8.GetString(content)))
                        _ids.Add(id);
                }
            }
            catch (Exception exception)
            {
                QuestEnhanceLog.Write("Loading quest block settings failed: " + exception.Message);
            }

            QuestEnhanceLog.Write(
                "Loaded quest block settings: enabled=" + (_enabled ? "true" : "false") +
                ", ids=" + FormatIDs(_ids));
        }

        void SaveEnabled(bool enabled)
        {
            try
            {
                DataStore.Set(EnabledStoreKey, enabled ? "true" : "false");
            }
            catch (Exception exception)
            {
                QuestEnhanceLog.Write("Saving quest block master switch failed: " + exception.Message);
            }
        }

        void SaveIDs()
        {
            try
            {
                string text;
                lock (_sync)
                    text = FormatIDs(_ids);

                DataStore.Set(IDsStoreKey, text);
            }
            catch (Exception exception)
            {
                QuestEnhanceLog.Write("Saving quest block ID list failed: " + exception.Message);
            }
        }

        static bool ParseEnabled(string value)
        {
            return string.Equals(value, "true", StringComparison.OrdinalIgnoreCase) ||
                   value == "1" ||
                   string.Equals(value, "on", StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(value, "yes", StringComparison.OrdinalIgnoreCase);
        }

        internal static int[] ParseIDs(string text)
        {
            var result = new SortedSet<int>();
            if (!string.IsNullOrEmpty(text))
            {
                foreach (var part in text.Split(new[] { ',', ';', ' ', '\t', '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries))
                {
                    int id;
                    if (int.TryParse(part.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out id) && id > 0)
                        result.Add(id);
                }
            }

            return new List<int>(result).ToArray();
        }

        internal static string FormatIDs(IEnumerable<int> ids)
        {
            var sorted = new SortedSet<int>();
            foreach (var id in ids)
            {
                if (id > 0)
                    sorted.Add(id);
            }

            var parts = new List<string>();
            foreach (var id in sorted)
                parts.Add(id.ToString(CultureInfo.InvariantCulture));

            return string.Join(",", parts.ToArray());
        }
    }
}
