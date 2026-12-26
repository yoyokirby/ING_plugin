using System;
using System.Collections.Generic;
using System.IO;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Sakuno.KanColle.Amatsukaze.Plugin.UseItemCheck
{
    internal static class UseItemIconLibrary
    {
        static readonly object Sync = new object();
        static readonly Dictionary<int, BitmapSource> Cache = new Dictionary<int, BitmapSource>();
        static readonly HashSet<int> Missing = new HashSet<int>();

        internal static string IconsDirectory
        {
            get
            {
                var directory = Path.GetDirectoryName(typeof(UseItemCheckPlugin).Assembly.Location);
                if (string.IsNullOrEmpty(directory))
                    directory = AppDomain.CurrentDomain.BaseDirectory;
                return Path.Combine(directory, "icons");
            }
        }

        internal static ImageSource GetIcon(int id)
        {
            if (id <= 0)
                return null;

            lock (Sync)
            {
                BitmapSource icon;
                if (Cache.TryGetValue(id, out icon))
                    return icon;
                if (Missing.Contains(id))
                    return null;

                var path = Path.Combine(IconsDirectory,
                    "common_itemicons_id_" + id.ToString(System.Globalization.CultureInfo.InvariantCulture) + ".png");
                if (!File.Exists(path))
                {
                    Missing.Add(id);
                    return null;
                }

                try
                {
                    var image = new BitmapImage();
                    image.BeginInit();
                    image.CacheOption = BitmapCacheOption.OnLoad;
                    image.CreateOptions = BitmapCreateOptions.IgnoreColorProfile;
                    image.UriSource = new Uri(path, UriKind.Absolute);
                    image.EndInit();
                    image.Freeze();

                    Cache[id] = image;
                    return image;
                }
                catch (Exception exception)
                {
                    Missing.Add(id);
                    UseItemCheckLog.WriteOnce("icon-load-" + id.ToString(System.Globalization.CultureInfo.InvariantCulture),
                        "Loading item icon " + id.ToString(System.Globalization.CultureInfo.InvariantCulture) + " failed: " + exception.Message);
                    return null;
                }
            }
        }
    }
}
