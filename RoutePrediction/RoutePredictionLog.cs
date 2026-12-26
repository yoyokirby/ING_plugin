using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace Sakuno.KanColle.Amatsukaze.Plugin.RoutePrediction
{
    internal static class RoutePredictionLog
    {
        static readonly object Sync = new object();
        static readonly HashSet<string> WrittenKeys = new HashSet<string>(StringComparer.Ordinal);
        static readonly string LogPath = BuildLogPath();

        internal static void WriteOnce(string key, string message)
        {
            lock (Sync)
            {
                if (WrittenKeys.Contains(key))
                    return;

                WrittenKeys.Add(key);
            }

            Write(message);
        }

        internal static void Write(string message)
        {
            try
            {
                lock (Sync)
                {
                    File.AppendAllText(
                        LogPath,
                        DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff", CultureInfo.InvariantCulture) + " " + message + Environment.NewLine,
                        Encoding.UTF8);
                }
            }
            catch
            {
            }
        }

        static string BuildLogPath()
        {
            try
            {
                var assemblyDirectory = Path.GetDirectoryName(typeof(RoutePredictionLog).Assembly.Location);
                if (string.IsNullOrEmpty(assemblyDirectory))
                    assemblyDirectory = AppDomain.CurrentDomain.BaseDirectory;

                return Path.Combine(assemblyDirectory, "routeprediction.log");
            }
            catch
            {
                return Path.Combine(Path.GetTempPath(), "routeprediction.log");
            }
        }
    }
}
