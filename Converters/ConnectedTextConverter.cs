using System;
using System.Globalization;
using System.Windows.Data;

namespace BackgroundAutoClicker.Converters
{
    /// <summary>Converts the target-connected flag to a badge label.</summary>
    public class ConnectedTextConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            return (value is bool && (bool)value) ? "CONNECTED" : "DISCONNECTED";
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotSupportedException();
        }
    }
}
