using System;
using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace BackgroundAutoClicker.Converters
{
    /// <summary>
    /// Converts bool to Visibility. Non-empty strings and non-null objects also
    /// count as "true", so it can hide empty status text. Pass "Invert" as the
    /// converter parameter to show when false instead of true.
    /// </summary>
    public class BooleanToVisibilityConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            bool flag;
            if (value is bool)
            {
                flag = (bool)value;
            }
            else if (value is string)
            {
                flag = !string.IsNullOrEmpty((string)value);
            }
            else
            {
                flag = value != null;
            }
            bool invert = parameter is string && string.Equals((string)parameter, "Invert", StringComparison.OrdinalIgnoreCase);
            if (invert)
            {
                flag = !flag;
            }
            return flag ? Visibility.Visible : Visibility.Collapsed;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            return value is Visibility && (Visibility)value == Visibility.Visible;
        }
    }
}
