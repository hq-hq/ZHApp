// SeverityToColorConverter.cs
using System;
using System.Globalization;
using System.Windows.Data;
using System.Windows.Media;

namespace ZHApp.Converters
{
    public class SeverityToColorConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is string severity)
            {
                return severity switch
                {
                    "高" => new SolidColorBrush(Color.FromRgb(244, 67, 54)),   // 红色
                    "中" => new SolidColorBrush(Color.FromRgb(255, 152, 0)),   // 橙色
                    "低" => new SolidColorBrush(Color.FromRgb(76, 175, 80)),   // 绿色
                    _ => new SolidColorBrush(Color.FromRgb(96, 125, 139))      // 默认灰色
                };
            }
            return new SolidColorBrush(Color.FromRgb(96, 125, 139));
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}