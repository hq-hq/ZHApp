// AlarmToBackgroundColorConverter.cs
using System;
using System.Globalization;
using System.Windows.Data;
using System.Windows.Media;

namespace ZHApp.Converters
{
    public class AlarmToBackgroundColorConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is bool hasAlarm && hasAlarm)
            {
                return new SolidColorBrush(Color.FromArgb(0x20, 0xF4, 0x43, 0x36)); // 浅红色背景
            }
            return Brushes.Transparent;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}