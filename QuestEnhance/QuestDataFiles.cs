using System;
using System.IO;
using System.Reflection;
using System.Text;

namespace Sakuno.KanColle.Amatsukaze.Plugin.QuestEnhance
{
    /// <summary>
    /// Handles the replaceable JSON data files in the plugin directory:
    /// QuestRequirements.json (Kanxy format), BasicString.json (Kanxy comment
    /// format) and the generated QuestRequirements.missing.json.
    /// </summary>
    internal sealed class QuestDataFiles
    {
        internal const string RequirementsFileName = "QuestRequirements.json";
        internal const string BasicStringFileName = "BasicString.json";
        internal const string MissingFileName = "QuestRequirements.missing.json";

        internal string DirectoryPath { get; private set; }
        internal string RequirementsPath { get; private set; }
        internal string BasicStringPath { get; private set; }
        internal string MissingPath { get; private set; }

        internal QuestDataFiles(string directory)
        {
            DirectoryPath = directory;
            RequirementsPath = Path.Combine(directory, RequirementsFileName);
            BasicStringPath = Path.Combine(directory, BasicStringFileName);
            MissingPath = Path.Combine(directory, MissingFileName);
        }

        internal static QuestDataFiles ForPlugin()
        {
            var assembly = typeof(QuestDataFiles).Assembly;
            var directory = string.Empty;
            try
            {
                directory = Path.GetDirectoryName(assembly.Location);
            }
            catch
            {
            }

            if (string.IsNullOrEmpty(directory))
                directory = AppDomain.CurrentDomain.BaseDirectory;

            return new QuestDataFiles(directory);
        }

        internal void EnsureDefaults()
        {
            EnsureFile(RequirementsPath, "QuestEnhance.QuestRequirements.json");
            EnsureFile(BasicStringPath, "QuestEnhance.BasicString.json");
        }

        void EnsureFile(string path, string resourceName)
        {
            if (File.Exists(path))
                return;

            try
            {
                var text = ReadEmbeddedText(resourceName);
                if (text == null)
                {
                    QuestEnhanceLog.Write("Embedded default data resource not found: " + resourceName);
                    return;
                }

                File.WriteAllText(path, text, new UTF8Encoding(false));
                QuestEnhanceLog.Write("Wrote default data file: " + path);
            }
            catch (Exception exception)
            {
                QuestEnhanceLog.Write("Failed to create default data file " + path + ": " + exception);
            }
        }

        static string ReadEmbeddedText(string resourceName)
        {
            var assembly = typeof(QuestDataFiles).Assembly;
            using (var stream = assembly.GetManifestResourceStream(resourceName))
            {
                if (stream == null)
                    return null;

                using (var reader = new StreamReader(stream, Encoding.UTF8, true))
                    return reader.ReadToEnd();
            }
        }
    }
}
