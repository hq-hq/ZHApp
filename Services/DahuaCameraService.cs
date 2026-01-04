// DahuaCameraService.cs - 大华摄像头服务
using System;
using System.Collections.Concurrent;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using ZHApp.Helpers;
using ZHApp.Models;

namespace ZHApp.Services
{
    public class DahuaCameraService : ICameraService
    {
        private readonly ConcurrentDictionary<string, CameraConnection> _connections = new();
        private readonly HttpClient _httpClient;
        private readonly Dispatcher _dispatcher;
        private bool _isDisposed;

        public event EventHandler<CameraFrameEventArgs> FrameReceived;

        public DahuaCameraService()
        {
            _httpClient = new HttpClient(new HttpClientHandler
            {
                UseDefaultCredentials = false,
                Credentials = new NetworkCredential("admin", "admin") // 默认凭据
            });
            _httpClient.Timeout = TimeSpan.FromSeconds(10);

            _dispatcher = Dispatcher.CurrentDispatcher;
        }

        public bool IsConnected(string deviceNum)
        {
            return _connections.TryGetValue(deviceNum, out var conn) && conn.IsActive;
        }

        public async Task<bool> ConnectAsync(string deviceNum)
        {
            if (_connections.TryGetValue(deviceNum, out var existingConn))
            {
                if (existingConn.IsActive)
                    return true;
                else
                    _connections.TryRemove(deviceNum, out _);
            }

            try
            {
                // 从数据库获取摄像头配置
                var device = await SqlSugarHelper.Db.Queryable<Devices>()
                    .Where(d => d.DeviceNum == deviceNum)
                    .FirstAsync();

                if (device == null || string.IsNullOrEmpty(device.CameraIpAddress))
                    return false;

                var connection = new CameraConnection
                {
                    DeviceNum = deviceNum,
                    IpAddress = device.CameraIpAddress,
                    Port = device.CameraPort,
                    Username = device.CameraUsername ?? "admin",
                    Password = device.CameraPassword ?? "admin"
                };

                // 测试连接
                var testUrl = $"http://{connection.IpAddress}:{connection.Port}/cgi-bin/snapshot.cgi";
                var request = new HttpRequestMessage(HttpMethod.Get, testUrl);
                request.Headers.Add("Authorization",
                    Convert.ToBase64String(System.Text.Encoding.ASCII.GetBytes(
                        $"{connection.Username}:{connection.Password}")));

                var response = await _httpClient.SendAsync(request);
                if (response.IsSuccessStatusCode)
                {
                    connection.IsActive = true;
                    _connections[deviceNum] = connection;

                    // 启动视频流线程
                    StartVideoStream(connection);

                    return true;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"摄像头连接失败: {ex.Message}");
            }

            return false;
        }

        private void StartVideoStream(CameraConnection connection)
        {
            Task.Run(async () =>
            {
                while (!_isDisposed && _connections.ContainsKey(connection.DeviceNum))
                {
                    try
                    {
                        var frame = await GetFrameAsync(connection);
                        if (frame != null)
                        {
                            _dispatcher.Invoke(() =>
                            {
                                FrameReceived?.Invoke(this, new CameraFrameEventArgs
                                {
                                    DeviceNum = connection.DeviceNum,
                                    Frame = frame,
                                    Timestamp = DateTime.Now
                                });
                            });
                        }
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"获取摄像头帧失败: {ex.Message}");
                        await Task.Delay(1000); // 出错后等待1秒重试
                    }

                    await Task.Delay(100); // 10 FPS
                }
            });
        }

        private async Task<BitmapImage> GetFrameAsync(CameraConnection connection)
        {
            try
            {
                var url = $"http://{connection.IpAddress}:{connection.Port}/cgi-bin/snapshot.cgi";
                var request = new HttpRequestMessage(HttpMethod.Get, url);
                request.Headers.Add("Authorization",
                    Convert.ToBase64String(System.Text.Encoding.ASCII.GetBytes(
                        $"{connection.Username}:{connection.Password}")));

                using var response = await _httpClient.SendAsync(request);
                if (response.IsSuccessStatusCode)
                {
                    using var stream = await response.Content.ReadAsStreamAsync();
                    var bitmap = new BitmapImage();

                    await Task.Run(() =>
                    {
                        bitmap.BeginInit();
                        bitmap.CacheOption = BitmapCacheOption.OnLoad;
                        bitmap.StreamSource = stream;
                        bitmap.EndInit();
                        bitmap.Freeze(); // 跨线程安全
                    });

                    return bitmap;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"获取摄像头快照失败: {ex.Message}");
            }

            return null;
        }

        public async Task<BitmapImage> GetSnapshotAsync(string deviceNum)
        {
            if (_connections.TryGetValue(deviceNum, out var connection))
            {
                return await GetFrameAsync(connection);
            }
            return null;
        }

        public async Task DisconnectAsync(string deviceNum)
        {
            if (_connections.TryRemove(deviceNum, out var connection))
            {
                connection.IsActive = false;
                // 清理资源
                await Task.CompletedTask;
            }
        }

        public void Dispose()
        {
            if (_isDisposed) return;

            _isDisposed = true;

            foreach (var deviceNum in _connections.Keys)
            {
                DisconnectAsync(deviceNum).Wait();
            }

            _httpClient?.Dispose();
        }

        private class CameraConnection
        {
            public string DeviceNum { get; set; }
            public string IpAddress { get; set; }
            public int Port { get; set; }
            public string Username { get; set; }
            public string Password { get; set; }
            public bool IsActive { get; set; }
        }
    }
}