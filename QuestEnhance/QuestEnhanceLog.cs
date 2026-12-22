using System;
using System.Globalization;
using System.IO;
using System.Text;

namespace Sakuno.KanColle.Amatsukaze.Plugin.QuestEnhance
{
    internal static class QuestEnhanceLog
    {
        static readonly object Sync = new object();
        static readonly string LogPath = BuildLogPath();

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
                var assemblyDirectory = Path.GetDirectoryName(typeof(QuestEnhanceLog).Assembly.Location);
                if (string.IsNullOrEmpty(assemblyDirectory))
                    assemblyDirectory = AppDomain.CurrentDomain.BaseDirectory;

                return Path.Combine(assemblyDirectory, "questenhance.log");
            }
            catch
            {
                return Path.Combine(Path.GetTempPath(), "questenhance.log");
            }
        }
    }
}
