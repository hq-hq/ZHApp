using System;
using System.Collections.Concurrent;
using System.IO;
using System.Text;
using System.Threading.Tasks;

namespace ZHApp.Services
{
    public interface ILoggerService
    {
        void LogInfo(string message, string source = "Application");
        void LogWarning(string message, string source = "Application");
        void LogError(string message, Exception ex = null, string source = "Application");
        void LogDebug(string message, string source = "Application");
        Task<List<LogEntry>> GetLogsAsync(DateTime date, string level = null);
        Task ClearOldLogsAsync(int daysToKeep = 30);
    }

    public class LogEntry
    {
        public DateTime Timestamp { get; set; }
        public string Level { get; set; }
        public string Source { get; set; }
        public string Message { get; set; }
        public string Exception { get; set; }
    }

    public class LoggerService : ILoggerService, IDisposable
    {
        private readonly string _logDirectory;
        private readonly ConcurrentQueue<LogEntry> _logQueue = new ConcurrentQueue<LogEntry>();
        private readonly System.Threading.Timer _flushTimer;
        private readonly int _maxLogSizeMB = 10; // 每个日志文件最大10MB
        private readonly object _lock = new object();
        private bool _isDisposed;

        public LoggerService()
        {
            // 日志目录：程序所在目录的 Logs 文件夹
            _logDirectory = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Logs");
            if (!Directory.Exists(_logDirectory))
            {
                Directory.CreateDirectory(_logDirectory);
            }

            // 定时刷新日志到文件（每5秒）
            _flushTimer = new System.Threading.Timer(FlushLogs, null, 5000, 5000);
        }

        public void LogInfo(string message, string source = "Application")
        {
            Log("INFO", message, null, source);
        }

        public void LogWarning(string message, string source = "Application")
        {
            Log("WARNING", message, null, source);
        }

        public void LogError(string message, Exception ex = null, string source = "Application")
        {
            Log("ERROR", message, ex?.ToString(), source);
        }

        public void LogDebug(string message, string source = "Application")
        {
            Log("DEBUG", message, null, source);
        }

        private void Log(string level, string message, string exception, string source)
        {
            var logEntry = new LogEntry
            {
                Timestamp = DateTime.Now,
                Level = level,
                Source = source,
                Message = message,
                Exception = exception
            };

            _logQueue.Enqueue(logEntry);
        }

        private void FlushLogs(object state)
        {
            if (_logQueue.IsEmpty) return;

            lock (_lock)
            {
                try
                {
                    var logFilePath = GetTodayLogFilePath();

                    // 检查文件大小，如果超过限制则滚动
                    if (File.Exists(logFilePath))
                    {
                        var fileInfo = new FileInfo(logFilePath);
                        if (fileInfo.Length > _maxLogSizeMB * 1024 * 1024)
                        {
                            var backupPath = logFilePath.Replace(".log", $".{DateTime.Now:yyyyMMddHHmmss}.log");
                            File.Move(logFilePath, backupPath);
                        }
                    }

                    using (var writer = new StreamWriter(logFilePath, true, Encoding.UTF8))
                    {
                        while (_logQueue.TryDequeue(out var logEntry))
                        {
                            var logLine = $"{logEntry.Timestamp:yyyy-MM-dd HH:mm:ss.fff} [{logEntry.Level}] [{logEntry.Source}] {logEntry.Message}";
                            if (!string.IsNullOrEmpty(logEntry.Exception))
                            {
                                logLine += $" Exception: {logEntry.Exception}";
                            }
                            writer.WriteLine(logLine);
                        }
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"写入日志失败: {ex.Message}");
                }
            }
        }

        private string GetTodayLogFilePath()
        {
            return Path.Combine(_logDirectory, $"log_{DateTime.Now:yyyyMMdd}.log");
        }

        public async Task<List<LogEntry>> GetLogsAsync(DateTime date, string level = null)
        {
            return await Task.Run(() =>
            {
                var logs = new List<LogEntry>();
                var logFilePath = Path.Combine(_logDirectory, $"log_{date:yyyyMMdd}.log");

                if (!File.Exists(logFilePath))
                    return logs;

                foreach (var line in File.ReadLines(logFilePath))
                {
                    try
                    {
                        var logEntry = ParseLogLine(line);
                        if (logEntry != null && (level == null || logEntry.Level == level))
                        {
                            logs.Add(logEntry);
                        }
                    }
                    catch
                    {
                        // 忽略解析失败的日志行
                    }
                }

                return logs.OrderByDescending(l => l.Timestamp).ToList();
            });
        }

        private LogEntry ParseLogLine(string line)
        {
            try
            {
                var parts = line.Split(new[] { ' ' }, 4);
                if (parts.Length < 4) return null;

                var timestamp = DateTime.ParseExact(parts[0] + " " + parts[1], "yyyy-MM-dd HH:mm:ss.fff", null);

                var levelStart = parts[2].IndexOf('[') + 1;
                var levelEnd = parts[2].IndexOf(']');
                var level = parts[2].Substring(levelStart, levelEnd - levelStart);

                var sourceStart = parts[2].LastIndexOf('[') + 1;
                var sourceEnd = parts[2].LastIndexOf(']');
                var source = parts[2].Substring(sourceStart, sourceEnd - sourceStart);

                var message = parts[3];

                return new LogEntry
                {
                    Timestamp = timestamp,
                    Level = level,
                    Source = source,
                    Message = message
                };
            }
            catch
            {
                return null;
            }
        }

        public async Task ClearOldLogsAsync(int daysToKeep = 30)
        {
            await Task.Run(() =>
            {
                var cutoffDate = DateTime.Now.AddDays(-daysToKeep);
                foreach (var file in Directory.GetFiles(_logDirectory, "log_*.log"))
                {
                    var fileName = Path.GetFileNameWithoutExtension(file);
                    if (fileName.Length > 4)
                    {
                        var dateStr = fileName.Substring(4); // 去掉 "log_"
                        if (DateTime.TryParseExact(dateStr, "yyyyMMdd", null,
                            System.Globalization.DateTimeStyles.None, out var fileDate))
                        {
                            if (fileDate < cutoffDate)
                            {
                                try
                                {
                                    File.Delete(file);
                                }
                                catch (Exception ex)
                                {
                                    Console.WriteLine($"删除旧日志文件失败: {ex.Message}");
                                }
                            }
                        }
                    }
                }
            });
        }

        public void Dispose()
        {
            if (_isDisposed) return;

            _isDisposed = true;
            _flushTimer?.Dispose();
            FlushLogs(null); // 最后一次刷新
        }
    }
}