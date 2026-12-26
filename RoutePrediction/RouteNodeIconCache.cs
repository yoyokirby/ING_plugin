using System;
using System.Collections.Generic;
using System.IO;
using System.Windows.Media.Imaging;

namespace Sakuno.KanColle.Amatsukaze.Plugin.RoutePrediction
{
    internal static class RouteNodeIconCache
    {
        static readonly Dictionary<string, BitmapImage> Icons =
            new Dictionary<string, BitmapImage>(StringComparer.Ordinal);

        internal static BitmapImage Get(string path)
        {
            if (string.IsNullOrEmpty(path))
                return null;

            BitmapImage icon;
            if (Icons.TryGetValue(path, out icon))
                return icon;

            var fileName = path;
            var slash = fileName.LastIndexOf('/');
            if (slash >= 0)
                fileName = fileName.Substring(slash + 1);
            var resource = "RoutePrediction.icons.node." + fileName;

            try
            {
                using (var stream = typeof(RouteNodeIconCache).Assembly.GetManifestResourceStream(resource))
                {
                    if (stream == null)
                        return null;

                    using (var memory = new MemoryStream())
                    {
                        stream.CopyTo(memory);
                        memory.Position = 0;
                        icon = new BitmapImage();
                        icon.BeginInit();
                        icon.CacheOption = BitmapCacheOption.OnLoad;
                        icon.StreamSource = memory;
                        icon.EndInit();
                        icon.Freeze();
                    }
                }
            }
            catch
            {
                icon = null;
            }

            Icons[path] = icon;
            return icon;
        }
    }
}
