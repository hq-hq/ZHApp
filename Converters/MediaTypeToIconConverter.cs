// MediaTypeToIconConverter.cs
using System;
using System.Globalization;
using System.Windows.Data;

namespace ZHApp.Converters
{
    public class MediaTypeToIconConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            return value?.ToString() switch
            {
                "video" => "Video",
                "image" => "Image",
                _ => "File"
            };
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}