using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace Sakuno.KanColle.Amatsukaze.Plugin.QuestEnhance
{
    internal sealed class QuestMissingQuest
    {
        internal int ID;
        internal string Title;
    }

    /// <summary>
    /// Loads the replaceable Kanxy quest requirement database and the generated
    /// missing-requirement file. Both files are checked for timestamp changes
    /// so replacing QuestRequirements.json takes effect without restarting ING.
    /// </summary>
    internal sealed class QuestRequirementStore
    {
        readonly QuestDataFiles _files;

        QuestShipCatalogue _catalogue;
        QuestShipClassData _classData;

        JArray _mainRaw;
        DateTime _mainStamp;
        long _mainLength;
        bool _mainExists;
        bool _mainLoaded;
        bool _mainLoadFailed;
        Dictionary<int, List<QuestRequirementEntry>> _mainByID;

        JArray _supplementRaw;
        DateTime _supplementStamp;
        long _supplementLength;
        bool _supplementExists;
        bool _supplementValid = true;
        Dictionary<int, List<QuestRequirementEntry>> _supplementByID;
        HashSet<int> _supplementIDs;

        int _version;
        string _lastLoadError;

        internal QuestRequirementStore(QuestDataFiles files)
        {
            if (files == null)
                throw new ArgumentNullException("files");

            _files = files;
            _mainByID = new Dictionary<int, List<QuestRequirementEntry>>();
            _supplementByID = new Dictionary<int, List<QuestRequirementEntry>>();
            _supplementIDs = new HashSet<int>();
        }

        internal QuestDataFiles Files
        {
            get { return _files; }
        }

        internal int Version
        {
            get { return _version; }
        }

        internal bool DatabaseAvailable
        {
            get { return _mainLoaded; }
        }

        internal bool SupplementAvailable
        {
            get { return _supplementValid; }
        }

        internal string LastLoadError
        {
            get { return _lastLoadError; }
        }

        internal void SetCatalogue(QuestShipCatalogue catalogue, QuestShipClassData classData)
        {
            if (_catalogue == catalogue && _classData == classData)
                return;

            _catalogue = catalogue;
            _classData = classData;

            if (_catalogue == null)
                return;

            if (_mainRaw != null && !_mainLoaded)
                ParseMain(true);

            if (_supplementRaw != null)
                ParseSupplement(true);
        }

        internal void Poll()
        {
            PollMain();
            PollSupplement();
        }

        void PollMain()
        {
            try
            {
                var info = new FileInfo(_files.RequirementsPath);
                if (!info.Exists)
                {
                    if (_mainExists || _mainLoaded)
                    {
                        _mainExists = false;
                        _mainLoaded = false;
                        _mainLoadFailed = false;
                        _mainRaw = null;
                        _mainByID = new Dictionary<int, List<QuestRequirementEntry>>();
                        _version++;
                        _lastLoadError = "QuestRequirements.json is missing.";
                        QuestEnhanceLog.Write("Quest requirement database disappeared: " + _files.RequirementsPath);
                    }
                    return;
                }

                if (_mainExists &&
                    !_mainLoadFailed &&
                    _mainRaw != null &&
                    info.LastWriteTimeUtc.Ticks == _mainStamp.Ticks &&
                    info.Length == _mainLength)
                {
                    return;
                }

                _mainExists = true;
                _mainStamp = info.LastWriteTimeUtc;
                _mainLength = info.Length;

                var text = File.ReadAllText(_files.RequirementsPath, Encoding.UTF8);
                var raw = JArray.Parse(text);
                _mainRaw = raw;
                _mainLoadFailed = false;

                if (_catalogue == null)
                {
                    _mainLoaded = false;
                    return;
                }

                ParseMain(true);
            }
            catch (Exception exception)
            {
                _mainLoadFailed = true;
                _lastLoadError = exception.Message;
                QuestEnhanceLog.WriteOnce(
                    "quest-requirement-main-load",
                    "Failed to load QuestRequirements.json: " + exception);
            }
        }

        void PollSupplement()
        {
            try
            {
                var info = new FileInfo(_files.MissingPath);
                if (!info.Exists)
                {
                    if (_supplementExists)
                    {
                        _supplementExists = false;
                        _supplementValid = true;
                        _supplementRaw = null;
                        _supplementByID = new Dictionary<int, List<QuestRequirementEntry>>();
                        _supplementIDs = new HashSet<int>();
                        _version++;
                    }
                    return;
                }

                if (_supplementExists &&
                    _supplementValid &&
                    _supplementRaw != null &&
                    info.LastWriteTimeUtc.Ticks == _supplementStamp.Ticks &&
                    info.Length == _supplementLength)
                {
                    return;
                }

                _supplementExists = true;
                _supplementStamp = info.LastWriteTimeUtc;
                _supplementLength = info.Length;

                var text = File.ReadAllText(_files.MissingPath, Encoding.UTF8);
                var raw = JArray.Parse(text);
                _supplementRaw = raw;
                _supplementValid = true;
                _lastLoadError = null;

                if (_catalogue != null)
                    ParseSupplement(true);
            }
            catch (Exception exception)
            {
                _supplementValid = false;
                _lastLoadError = exception.Message;
                QuestEnhanceLog.WriteOnce(
                    "quest-requirement-missing-load",
                    "Failed to load QuestRequirements.missing.json: " + exception);
            }
        }

        void ParseMain(bool incrementVersion)
        {
            _mainLoadFailed = false;
            var entries = QuestRequirementParser.Parse(_mainRaw, _catalogue, _classData);
            var byID = new Dictionary<int, List<QuestRequirementEntry>>();
            foreach (var entry in entries)
            {
                List<QuestRequirementEntry> list;
                if (!byID.TryGetValue(entry.ID, out list))
                {
                    list = new List<QuestRequirementEntry>();
                    byID[entry.ID] = list;
                }
                list.Add(entry);
            }

            _mainByID = byID;
            _mainLoaded = true;
            _lastLoadError = null;
            if (incrementVersion)
                _version++;
            QuestEnhanceLog.Write(
                "Loaded QuestRequirements.json: entries=" + entries.Count +
                " ids=" + byID.Count);
        }

        void ParseSupplement(bool incrementVersion)
        {
            var entries = QuestRequirementParser.Parse(_supplementRaw, _catalogue, _classData);
            var byID = new Dictionary<int, List<QuestRequirementEntry>>();
            var ids = new HashSet<int>();

            foreach (var entry in entries)
            {
                ids.Add(entry.ID);
                if (!entry.RequirementsProvided)
                    continue;

                List<QuestRequirementEntry> list;
                if (!byID.TryGetValue(entry.ID, out list))
                {
                    list = new List<QuestRequirementEntry>();
                    byID[entry.ID] = list;
                }
                list.Add(entry);
            }

            _supplementByID = byID;
            _supplementIDs = ids;
            if (incrementVersion)
                _version++;
            QuestEnhanceLog.Write(
                "Loaded QuestRequirements.missing.json: ids=" + ids.Count +
                " usableIds=" + byID.Count);
        }

        internal bool TryGetMainEntries(int id, out IList<QuestRequirementEntry> entries)
        {
            List<QuestRequirementEntry> list;
            if (_mainByID.TryGetValue(id, out list))
            {
                entries = list;
                return true;
            }

            entries = null;
            return false;
        }

        internal bool TryGetSupplementEntries(int id, out IList<QuestRequirementEntry> entries)
        {
            List<QuestRequirementEntry> list;
            if (_supplementByID.TryGetValue(id, out list))
            {
                entries = list;
                return true;
            }

            entries = null;
            return false;
        }

        internal bool HasSupplementEntry(int id)
        {
            return _supplementIDs.Contains(id);
        }

        internal bool EnsureMissingPlaceholders(
            IList<QuestMissingQuest> missing,
            out int writtenCount)
        {
            writtenCount = 0;
            if (missing == null || missing.Count == 0)
                return false;

            if (!_mainLoaded || _catalogue == null)
                return false;

            if (!_supplementValid)
                return false;

            try
            {
                var raw = _supplementRaw;
                if (raw == null)
                    raw = new JArray();

                var knownIDs = new HashSet<int>();
                foreach (var item in raw)
                {
                    var obj = item as JObject;
                    if (obj == null)
                        continue;

                    int id;
                    if (int.TryParse(obj["ID"] == null ? string.Empty : obj["ID"].ToString(), out id))
                        knownIDs.Add(id);
                }

                var changed = false;
                foreach (var item in missing)
                {
                    if (item == null || item.ID <= 0 || knownIDs.Contains(item.ID) || _mainByID.ContainsKey(item.ID))
                        continue;

                    var obj = new JObject();
                    obj["ID"] = item.ID;
                    obj["任务名"] = item.Title ?? string.Empty;
                    obj["要求"] = JValue.CreateNull();
                    raw.Add(obj);
                    knownIDs.Add(item.ID);
                    changed = true;
                    writtenCount++;
                }

                if (!changed)
                {
                    _supplementRaw = raw;
                    return false;
                }

                var text = raw.ToString(Formatting.Indented) + Environment.NewLine;
                File.WriteAllText(_files.MissingPath, text, new UTF8Encoding(false));

                _supplementRaw = raw;
                _supplementExists = true;
                _supplementValid = true;
                var info = new FileInfo(_files.MissingPath);
                if (info.Exists)
                {
                    _supplementStamp = info.LastWriteTimeUtc;
                    _supplementLength = info.Length;
                }

                ParseSupplement(true);
                return true;
            }
            catch (Exception exception)
            {
                _lastLoadError = exception.Message;
                QuestEnhanceLog.WriteOnce(
                    "quest-requirement-missing-write",
                    "Failed to write QuestRequirements.missing.json: " + exception);
                return false;
            }
        }
    }
}
