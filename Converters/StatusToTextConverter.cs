using System;
using System.Globalization;
using System.Windows.Data;
using BackgroundAutoClicker.Enums;

namespace BackgroundAutoClicker.Converters
{
    /// <summary>
    /// Converts <see cref="ClickerStatus"/> to a short display string for the status badge.
    /// </summary>
    public class StatusToTextConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (!(value is ClickerStatus))
            {
                return "UNKNOWN";
            }

            ClickerStatus status = (ClickerStatus)value;
            switch (status)
            {
                case ClickerStatus.Idle:
                    return "IDLE";
                case ClickerStatus.Running:
                    return "RUNNING";
                case ClickerStatus.Paused:
                    return "PAUSED";
                case ClickerStatus.Stopping:
                    return "STOPPING";
                case ClickerStatus.TargetNotFound:
                    return "TARGET NOT FOUND";
                case ClickerStatus.Error:
                    return "ERROR";
                default:
                    return status.ToString().ToUpperInvariant();
            }
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotSupportedException();
        }
    }
}
