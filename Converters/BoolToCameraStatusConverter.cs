// BoolToCameraStatusConverter.cs
using System;
using System.Globalization;
using System.Windows.Data;

namespace ZHApp.Converters
{
    public class BoolToCameraStatusConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is bool isConnected)
            {
                return isConnected ? "已连接" : "未连接";
            }
            return "未知";
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}