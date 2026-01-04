// AlarmLevelToColorConverter.cs
using System;
using System.Globalization;
using System.Windows.Data;
using System.Windows.Media;

namespace ZHApp.Converters
{
    public class AlarmLevelToColorConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is int alarmLevel)
            {
                return alarmLevel switch
                {
                    0 => Brushes.Green,    // 正常
                    1 => Brushes.Orange,   // 警告
                    2 => Brushes.Red,      // 严重
                    _ => Brushes.Gray
                };
            }
            return Brushes.Gray;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}