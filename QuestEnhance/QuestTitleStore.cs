using Sakuno.KanColle.Amatsukaze.Game;
using Sakuno.KanColle.Amatsukaze.Game.Models;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace Sakuno.KanColle.Amatsukaze.Plugin.QuestEnhance
{
    /// <summary>
    /// Resolves quest titles for the blocked-quest list. The primary source is
    /// Kanxy's quest.csv (quest IDs are the #内部ID column and titles are the
    /// 任务名 column). The configured Kanxy directory is used directly, so no
    /// extra file copy is needed. A title found in the current ING quest table
    /// is used as a fallback.
    /// </summary>
    internal static class QuestTitleStore
    {
        static readonly object Sync = new object();
        static Dictionary<int, string> s_Titles = new Dictionary<int, string>();
        static string s_LoadedPath = string.Empty;
        static DateTime s_LoadedStampUtc;
        static long s_LoadedLength = -1;

        internal static string GetTitle(int id)
        {
            if (id <= 0)
                return null;

            EnsureLoaded();

            lock (Sync)
            {
                string title;
                if (s_Titles.TryGetValue(id, out title) && !string.IsNullOrEmpty(title))
                    return title;
            }

            return TryGetLiveTitle(id);
        }

        static void EnsureLoaded()
        {
            var path = FindQuestCsv();
            if (string.IsNullOrEmpty(path))
                return;

            DateTime stamp;
            long length;
            try
            {
                var info = new FileInfo(path);
                if (!info.Exists)
                    return;
                stamp = info.LastWriteTimeUtc;
                length = info.Length;
            }
            catch
            {
                return;
            }

            lock (Sync)
            {
                if (string.Equals(s_LoadedPath, path, StringComparison.OrdinalIgnoreCase) &&
                    s_LoadedStampUtc == stamp && s_LoadedLength == length)
                {
                    return;
                }
            }

            try
            {
                var titles = ParseCsv(File.ReadAllText(path, Encoding.UTF8));
                lock (Sync)
                {
                    s_Titles = titles;
                    s_LoadedPath = path;
                    s_LoadedStampUtc = stamp;
                    s_LoadedLength = length;
                }
                QuestEnhanceLog.Write("Loaded quest titles: " + titles.Count.ToString(CultureInfo.InvariantCulture) +
                    " source=" + path);
            }
            catch (Exception exception)
            {
                QuestEnhanceLog.WriteOnce("quest-titles-load", "Loading quest.csv failed: " + exception);
            }
        }

        static string FindQuestCsv()
        {
            var directory = QuestKanxySettings.Instance.Directory;
            if (string.IsNullOrEmpty(directory))
                return null;

            try
            {
                directory = directory.Trim().Trim('"');
                if (File.Exists(directory))
                {
                    if (string.Equals(Path.GetFileName(directory), "quest.csv", StringComparison.OrdinalIgnoreCase))
                        return directory;

                    directory = Path.GetDirectoryName(directory);
                    if (string.IsNullOrEmpty(directory))
                        return null;
                }

                if (!Directory.Exists(directory))
                    return null;

                var direct = Path.Combine(directory, "quest.csv");
                if (File.Exists(direct))
                    return direct;

                var files = Path.Combine(directory, "Files", "quest.csv");
                if (File.Exists(files))
                    return files;
            }
            catch
            {
            }

            return null;
        }

        static string TryGetLiveTitle(int id)
        {
            try
            {
                var game = KanColleGame.Current;
                if (game == null || game.Port == null || game.Port.Quests == null)
                    return null;

                Quest quest;
                if (game.Port.Quests.Table.TryGetValue(id, out quest) && quest != null)
                    return quest.Name;
            }
            catch
            {
            }

            return null;
        }

        /// <summary>
        /// Parses Kanxy's quest.csv. Quoted fields may contain commas, doubled
        /// quotes and newlines.
        /// </summary>
        internal static Dictionary<int, string> ParseCsv(string text)
        {
            var rows = ParseRows(text ?? string.Empty);
            var result = new Dictionary<int, string>();
            if (rows.Count == 0)
                return result;

            var idIndex = 0;
            var titleIndex = 2;
            var header = rows[0];
            var headerID = FindHeaderIndex(header, "内部ID");
            var headerTitle = FindHeaderIndex(header, "任务名");
            if (headerID >= 0)
                idIndex = headerID;
            if (headerTitle >= 0)
                titleIndex = headerTitle;

            var startRow = headerID >= 0 || headerTitle >= 0 ? 1 : 0;
            for (var i = startRow; i < rows.Count; i++)
            {
                var row = rows[i];
                if (row == null || idIndex >= row.Count || titleIndex >= row.Count)
                    continue;

                int id;
                if (!int.TryParse(row[idIndex].Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out id) ||
                    id <= 0)
                {
                    continue;
                }

                var title = row[titleIndex];
                if (!string.IsNullOrEmpty(title))
                    result[id] = title;
            }

            return result;
        }

        static int FindHeaderIndex(IList<string> header, string name)
        {
            for (var i = 0; i < header.Count; i++)
            {
                var text = (header[i] ?? string.Empty).Trim().TrimStart('\uFEFF');
                text = text.TrimStart('#').Trim();
                if (string.Equals(text, name, StringComparison.Ordinal))
                    return i;
            }
            return -1;
        }

        static List<List<string>> ParseRows(string text)
        {
            var rows = new List<List<string>>();
            var row = new List<string>();
            var field = new StringBuilder();
            var inQuotes = false;

            for (var i = 0; i < text.Length; i++)
            {
                var c = text[i];
                if (inQuotes)
                {
                    if (c == '"')
                    {
                        if (i + 1 < text.Length && text[i + 1] == '"')
                        {
                            field.Append('"');
                            i++;
                        }
                        else
                        {
                            inQuotes = false;
                        }
                    }
                    else
                    {
                        field.Append(c);
                    }
                    continue;
                }

                if (c == '"')
                {
                    inQuotes = true;
                }
                else if (c == ',')
                {
                    row.Add(field.ToString());
                    field.Length = 0;
                }
                else if (c == '\r' || c == '\n')
                {
                    if (c == '\r' && i + 1 < text.Length && text[i + 1] == '\n')
                        i++;

                    row.Add(field.ToString());
                    field.Length = 0;
                    if (row.Count > 1 || (row.Count == 1 && row[0].Length > 0))
                        rows.Add(row);
                    row = new List<string>();
                }
                else
                {
                    field.Append(c);
                }
            }

            if (field.Length > 0 || row.Count > 0)
            {
                row.Add(field.ToString());
                rows.Add(row);
            }

            return rows;
        }
    }
}
