using System;
using System.Globalization;
using System.IO;
using System.Windows.Data;

namespace ZHApp.Converters
{
    public class FilePathToMediaSourceConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is string filePath && !string.IsNullOrEmpty(filePath))
            {
                try
                {
                    // 去掉开头的斜杠
                    if (filePath.StartsWith("/"))
                        filePath = filePath.Substring(1);

                    // 如果是绝对路径
                    if (Path.IsPathRooted(filePath))
                    {
                        if (File.Exists(filePath))
                        {
                            return new Uri(filePath);
                        }
                    }
                    // 如果是相对路径，从程序目录查找
                    else
                    {
                        var fullPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, filePath);
                        if (File.Exists(fullPath))
                        {
                            return new Uri(fullPath);
                        }
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"加载视频失败: {ex.Message}");
                }
            }

            return null;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}