using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace Sakuno.KanColle.Amatsukaze.Plugin.ShipAndFleetAdvancedStatus
{
    internal static class ShipAndFleetAdvancedStatusLog
    {
        static readonly object s_Sync = new object();
        static readonly HashSet<string> s_WrittenOnce = new HashSet<string>(StringComparer.Ordinal);
        static readonly string s_Path = ResolvePath();

        internal static string LogPath
        {
            get { return s_Path; }
        }

        static string ResolvePath()
        {
            try
            {
                var directory = System.IO.Path.GetDirectoryName(typeof(ShipAndFleetAdvancedStatusLog).Assembly.Location);
                if (!string.IsNullOrEmpty(directory))
                    return System.IO.Path.Combine(directory, "shipandfleetadvancedstatus.log");
            }
            catch
            {
            }

            return System.IO.Path.Combine(System.IO.Path.GetTempPath(), "shipandfleetadvancedstatus.log");
        }

        internal static void Write(string message)
        {
            if (string.IsNullOrEmpty(message))
                return;

            lock (s_Sync)
            {
                try
                {
                    var line = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff", CultureInfo.InvariantCulture) +
                               " " + message + Environment.NewLine;
                    File.AppendAllText(s_Path, line, Encoding.UTF8);
                }
                catch
                {
                }
            }
        }

        internal static void WriteOnce(string key, string message)
        {
            if (string.IsNullOrEmpty(key))
            {
                Write(message);
                return;
            }

            lock (s_Sync)
            {
                if (s_WrittenOnce.Contains(key))
                    return;

                s_WrittenOnce.Add(key);

                try
                {
                    var line = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff", CultureInfo.InvariantCulture) +
                               " " + message + Environment.NewLine;
                    File.AppendAllText(s_Path, line, Encoding.UTF8);
                }
                catch
                {
                }
            }
        }
    }
}
