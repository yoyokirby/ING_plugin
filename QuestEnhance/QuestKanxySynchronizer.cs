using Newtonsoft.Json.Linq;
using System;
using System.IO;
using System.Text;

namespace Sakuno.KanColle.Amatsukaze.Plugin.QuestEnhance
{
    internal sealed class QuestKanxyUpdateResult
    {
        internal bool Success;
        internal string SourcePath;
        internal string TargetPath;
        internal string Directory;
        internal string Message;
        internal long Bytes;
    }

    /// <summary>
    /// Reads QuestRequirements.json from the configured Kanxy directory (or its
    /// Files subdirectory), validates it as a JSON array, and atomically replaces
    /// the plugin's copy. The existing requirement store notices the changed
    /// file and reloads it.
    /// </summary>
    internal static class QuestKanxySynchronizer
    {
        internal static QuestKanxyUpdateResult Update(string input, string targetPath)
        {
            var result = new QuestKanxyUpdateResult { TargetPath = targetPath };
            try
            {
                var sourcePath = ResolveSource(input, result);
                if (string.IsNullOrEmpty(sourcePath))
                {
                    if (string.IsNullOrEmpty(result.Message))
                        result.Message = "找不到 Kanxy 的 QuestRequirements.json。";
                    return result;
                }

                result.SourcePath = sourcePath;
                if (string.IsNullOrEmpty(result.Directory))
                    result.Directory = Path.GetDirectoryName(sourcePath);

                var text = File.ReadAllText(sourcePath, Encoding.UTF8);
                var array = JArray.Parse(text);
                var hasID = false;
                foreach (var token in array)
                {
                    var obj = token as JObject;
                    if (obj == null)
                        continue;
                    int id;
                    if (int.TryParse(ReadToken(obj["ID"]), out id) && id > 0)
                    {
                        hasID = true;
                        break;
                    }
                }

                if (!hasID)
                {
                    result.Message = "QuestRequirements.json 中没有可读取的任务 ID。";
                    return result;
                }

                result.Bytes = Encoding.UTF8.GetByteCount(text);
                if (string.IsNullOrEmpty(targetPath))
                {
                    result.Message = "插件数据目录未知，无法写入 QuestRequirements.json。";
                    return result;
                }

                var targetFull = Path.GetFullPath(targetPath);
                var sourceFull = Path.GetFullPath(sourcePath);
                result.TargetPath = targetFull;
                if (string.Equals(sourceFull, targetFull, StringComparison.OrdinalIgnoreCase))
                {
                    result.Success = true;
                    result.Message = "QuestRequirements.json 已经是插件使用的文件，正在重新读取（" +
                        result.Bytes.ToString() + " 字节）。";
                    QuestEnhanceLog.Write("Kanxy update source equals target: " + targetFull);
                    return result;
                }

                var targetDirectory = Path.GetDirectoryName(targetFull);
                if (string.IsNullOrEmpty(targetDirectory) || !Directory.Exists(targetDirectory))
                {
                    result.Message = "插件数据目录不存在：" + targetDirectory;
                    return result;
                }

                var temporary = targetFull + ".kanxy-" + Guid.NewGuid().ToString("N") + ".tmp";
                try
                {
                    File.WriteAllText(temporary, text, new UTF8Encoding(false));
                    if (File.Exists(targetFull))
                    {
                        try
                        {
                            File.Replace(temporary, targetFull, null);
                        }
                        catch (Exception)
                        {
                            File.Copy(temporary, targetFull, true);
                            File.Delete(temporary);
                        }
                    }
                    else
                    {
                        File.Move(temporary, targetFull);
                    }
                }
                finally
                {
                    if (File.Exists(temporary))
                    {
                        try
                        {
                            File.Delete(temporary);
                        }
                        catch
                        {
                        }
                    }
                }

                result.Success = true;
                result.Message = "已读取 " + sourcePath + "，更新 " + targetFull +
                    "（" + result.Bytes.ToString() + " 字节）。";
                QuestEnhanceLog.Write("Updated QuestRequirements.json from Kanxy: source=" +
                    sourcePath + " target=" + targetFull + " bytes=" + result.Bytes.ToString());
                return result;
            }
            catch (Exception exception)
            {
                result.Success = false;
                result.Message = "读取 QuestRequirements.json 失败：" + exception.Message;
                QuestEnhanceLog.Write("Kanxy QuestRequirements.json update failed: " + exception);
                return result;
            }
        }

        static string ResolveSource(string input, QuestKanxyUpdateResult result)
        {
            var text = (input ?? string.Empty).Trim();
            if (text.Length > 1 &&
                ((text[0] == '"' && text[text.Length - 1] == '"') ||
                 (text[0] == '\'' && text[text.Length - 1] == '\'')))
            {
                text = text.Substring(1, text.Length - 2).Trim();
            }

            if (text.Length == 0)
            {
                result.Message = "请输入 Kanxy.exe 所在目录。";
                return null;
            }

            try
            {
                text = Environment.ExpandEnvironmentVariables(text);
                var full = Path.GetFullPath(text);

                if (File.Exists(full))
                {
                    var fileName = Path.GetFileName(full);
                    if (string.Equals(fileName, "QuestRequirements.json", StringComparison.OrdinalIgnoreCase))
                    {
                        result.Directory = Path.GetDirectoryName(full);
                        return full;
                    }

                    if (string.Equals(fileName, "Kanxy.exe", StringComparison.OrdinalIgnoreCase))
                    {
                        var directory = Path.GetDirectoryName(full);
                        result.Directory = directory;
                        return ResolveInDirectory(directory, result);
                    }

                    result.Message = "所选路径是文件，请输入 Kanxy.exe 所在目录。";
                    return null;
                }

                if (!Directory.Exists(full))
                {
                    result.Message = "目录不存在：" + full;
                    return null;
                }

                result.Directory = full;
                return ResolveInDirectory(full, result);
            }
            catch (Exception exception)
            {
                result.Message = "Kanxy 目录无效：" + exception.Message;
                return null;
            }
        }

        static string ResolveInDirectory(string directory, QuestKanxyUpdateResult result)
        {
            var direct = Path.Combine(directory, "QuestRequirements.json");
            if (File.Exists(direct))
                return direct;

            var files = Path.Combine(directory, "Files", "QuestRequirements.json");
            if (File.Exists(files))
                return files;

            result.Message = "目录中没有 QuestRequirements.json：" + directory +
                "（也检查了 Files\\QuestRequirements.json）";
            return null;
        }

        static string ReadToken(JToken token)
        {
            return token == null || token.Type == JTokenType.Null ? string.Empty : token.ToString();
        }
    }
}
