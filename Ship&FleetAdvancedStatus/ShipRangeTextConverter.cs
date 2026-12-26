using System;
using System.Globalization;
using System.Windows.Data;

namespace Sakuno.KanColle.Amatsukaze.Plugin.ShipAndFleetAdvancedStatus
{
    /// <summary>
    /// Maps the display range value to the Japanese range text used by the
    /// fleet detail row. ING 1.17's Range enum only defines 1..4, but the
    /// current API can return 5, and kc-web's range table also defines up to
    /// 9; the same table is used here.
    /// </summary>
    internal sealed class ShipRangeTextConverter : IValueConverter
    {
        internal static readonly ShipRangeTextConverter Instance = new ShipRangeTextConverter();

        internal static string Format(int range)
        {
            switch (range)
            {
                case 1:
                    return "短";
                case 2:
                    return "中";
                case 3:
                    return "長";
                case 4:
                    return "超長";
                case 5:
                    return "超長+";
                case 6:
                    return "極";
                case 7:
                    return "極+";
                case 8:
                    return "極長";
                case 9:
                    return "極長+";
                default:
                    return string.Empty;
            }
        }

        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            int range;
            try
            {
                range = System.Convert.ToInt32(value, CultureInfo.InvariantCulture);
            }
            catch
            {
                return string.Empty;
            }

            return Format(range);
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            return Binding.DoNothing;
        }
    }
}
