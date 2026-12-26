using System;
using System.Globalization;
using System.Text;

namespace Sakuno.KanColle.Amatsukaze.Plugin.QuestEnhance
{
    /// <summary>
    /// Persists the user's Kanxy directory in ING's DataStore. The directory is
    /// used only as the source of a manual QuestRequirements.json refresh.
    /// </summary>
    internal sealed class QuestKanxySettings
    {
        const string DirectoryStoreKey = "questenhance.kanxy.directory";

        static readonly object InstanceLock = new object();
        static QuestKanxySettings s_Instance;

        readonly object _sync = new object();
        string _directory = string.Empty;

        internal static QuestKanxySettings Instance
        {
            get
            {
                lock (InstanceLock)
                {
                    if (s_Instance == null)
                        s_Instance = new QuestKanxySettings();
                    return s_Instance;
                }
            }
        }

        QuestKanxySettings()
        {
            Load();
        }

        internal string Directory
        {
            get
            {
                lock (_sync)
                    return _directory;
            }
        }

        internal void SetDirectory(string directory)
        {
            var normalized = (directory ?? string.Empty).Trim();
            lock (_sync)
            {
                if (string.Equals(_directory, normalized, StringComparison.Ordinal))
                    return;
                _directory = normalized;
            }

            try
            {
                DataStore.Set(DirectoryStoreKey, normalized);
                QuestEnhanceLog.Write("Saved Kanxy directory: " + normalized);
            }
            catch (Exception exception)
            {
                QuestEnhanceLog.Write("Saving Kanxy directory failed: " + exception.Message);
            }
        }

        void Load()
        {
            try
            {
                byte[] content;
                if (DataStore.TryGet(DirectoryStoreKey, out content) && content != null)
                    _directory = (Encoding.UTF8.GetString(content) ?? string.Empty).Trim();
            }
            catch (Exception exception)
            {
                QuestEnhanceLog.Write("Loading Kanxy directory failed: " + exception.Message);
            }

            QuestEnhanceLog.Write("Loaded Kanxy directory: " +
                (string.IsNullOrEmpty(_directory) ? "(not set)" : _directory));
        }
    }
}
