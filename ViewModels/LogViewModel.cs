using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System;
using System.Collections.ObjectModel;
using System.Threading.Tasks;
using System.Windows;
using ZHApp.Services;

namespace ZHApp.ViewModels
{
    public partial class LogViewModel : ObservableObject, IDisposable
    {
        private readonly ILoggerService _loggerService;

        [ObservableProperty]
        private ObservableCollection<LogEntry> _logs = new ObservableCollection<LogEntry>();

        [ObservableProperty]
        private DateTime _selectedDate = DateTime.Today;

        [ObservableProperty]
        private string _selectedLevel = "ALL";

        [ObservableProperty]
        private bool _isLoading;

        [ObservableProperty]
        private string _searchText;

        [ObservableProperty]
        private int _totalLogs = 0;

        [ObservableProperty]
        private string _logFilePath;

        public LogViewModel(ILoggerService loggerService)
        {
            _loggerService = loggerService;
            LoadTodayLogs();
        }

        [RelayCommand]
        async Task LoadLogs()
        {
            IsLoading = true;
            try
            {
                var logEntries = await _loggerService.GetLogsAsync(SelectedDate,
                    SelectedLevel == "ALL" ? null : SelectedLevel);

                App.Current.Dispatcher.Invoke(() =>
                {
                    Logs.Clear();
                    foreach (var log in logEntries)
                    {
                        if (string.IsNullOrEmpty(SearchText) ||
                            log.Message.Contains(SearchText, StringComparison.OrdinalIgnoreCase) ||
                            log.Source.Contains(SearchText, StringComparison.OrdinalIgnoreCase))
                        {
                            Logs.Add(log);
                        }
                    }
                    TotalLogs = Logs.Count;

                    // 设置日志文件路径
                    LogFilePath = System.IO.Path.Combine(
                        AppDomain.CurrentDomain.BaseDirectory,
                        "Logs",
                        $"log_{SelectedDate:yyyyMMdd}.log");
                });
            }
            catch (Exception ex)
            {
                MessageBox.Show($"加载日志失败: {ex.Message}", "错误",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                IsLoading = false;
            }
        }

        [RelayCommand]
        async Task LoadTodayLogs()
        {
            SelectedDate = DateTime.Today;
            await LoadLogs();
        }

        [RelayCommand]
        async Task Refresh()
        {
            await LoadLogs();
        }

        [RelayCommand]
        async Task ClearOldLogs()
        {
            var result = MessageBox.Show("确定要清理30天前的日志吗？", "确认",
                MessageBoxButton.YesNo, MessageBoxImage.Question);

            if (result == MessageBoxResult.Yes)
            {
                try
                {
                    await _loggerService.ClearOldLogsAsync();
                    MessageBox.Show("清理完成", "提示",
                        MessageBoxButton.OK, MessageBoxImage.Information);
                    await LoadLogs();
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"清理失败: {ex.Message}", "错误",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        [RelayCommand]
        void OpenLogFolder()
        {
            try
            {
                var logFolder = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Logs");
                if (System.IO.Directory.Exists(logFolder))
                {
                    System.Diagnostics.Process.Start("explorer.exe", logFolder);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"打开日志文件夹失败: {ex.Message}", "错误",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        [RelayCommand]
        void CopyLogLine(LogEntry logEntry)
        {
            if (logEntry != null)
            {
                var logText = $"{logEntry.Timestamp:yyyy-MM-dd HH:mm:ss.fff} [{logEntry.Level}] [{logEntry.Source}] {logEntry.Message}";
                Clipboard.SetText(logText);
                MessageBox.Show("已复制到剪贴板", "提示",
                    MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }

        public void Dispose()
        {
            // 清理资源
        }
    }
}