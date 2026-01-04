// StepNumberToColorConverter.cs
using System;
using System.Globalization;
using System.Windows.Data;
using System.Windows.Media;

namespace ZHApp.Converters
{
    public class StepNumberToColorConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is bool isCritical)
            {
                return isCritical ? new SolidColorBrush(Color.FromRgb(244, 67, 54)) :
                                   new SolidColorBrush(Color.FromRgb(33, 150, 243));
            }
            return new SolidColorBrush(Color.FromRgb(33, 150, 243));
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}