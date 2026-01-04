using MQTTnet;
using MQTTnet.Client;
using MQTTnet.Packets;
using MQTTnet.Protocol;
using System;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Timers;
using Timer = System.Timers.Timer;

namespace ZHApp.Services
{
    public class MqttClientService : IMqttClientService, IDisposable
    {
        private IMqttClient _mqttClient;
        private MqttClientOptions _options;
        private Timer _reconnectTimer;
        private bool _isDisposed;
        private readonly object _lock = new object();

        public bool IsConnected => _mqttClient?.IsConnected == true;

        public event EventHandler<MqttMessageEventArgs> MessageReceived;
        public event EventHandler<bool> ConnectionStatusChanged;

        private readonly string _server = "your-mqtt-server.com";
        private readonly int _port = 1883;
        private readonly string _clientId = $"ZHApp_{Guid.NewGuid():N}";

        public MqttClientService()
        {
            InitializeMqttClient();
        }

        private void InitializeMqttClient()
        {
            var factory = new MqttFactory();
            _mqttClient = factory.CreateMqttClient();

            // v4.x 版本中的新 API
            _options = new MqttClientOptions
            {
                ClientId = _clientId,
                CleanSession = false,
                KeepAlivePeriod = TimeSpan.FromSeconds(30),
                ChannelOptions = new MqttClientTcpOptions
                {
                    Server = _server,
                    Port = _port
                }
            };

            // 事件处理器需要单独设置
            _mqttClient.ConnectedAsync += async e =>
            {
                Console.WriteLine($"MQTT连接成功: {DateTime.Now}");
                OnConnectionStatusChanged(true);
                await ResubscribeTopics();
                await Task.CompletedTask;
            };

            _mqttClient.DisconnectedAsync += async e =>
            {
                Console.WriteLine($"MQTT连接断开: {e.Reason}");
                OnConnectionStatusChanged(false);

                if (!_isDisposed)
                {
                    await Task.Delay(TimeSpan.FromSeconds(5));
                    await TryReconnectAsync();
                }
                await Task.CompletedTask;
            };

            _mqttClient.ApplicationMessageReceivedAsync += async e =>
            {
                var payload = Encoding.UTF8.GetString(e.ApplicationMessage.PayloadSegment);

                var args = new MqttMessageEventArgs
                {
                    Topic = e.ApplicationMessage.Topic,
                    Payload = payload,
                    Timestamp = DateTime.Now
                };

                // 触发消息接收事件（已在使用者线程中）
                MessageReceived?.Invoke(this, args);
                await Task.CompletedTask;
            };

            // 设置重连定时器
            _reconnectTimer = new Timer(30000); // 30秒重连间隔
            _reconnectTimer.Elapsed += async (s, e) => await TryReconnectAsync();
            _reconnectTimer.AutoReset = false;

        }

        private async Task TryReconnectAsync()
        {
            lock (_lock)
            {
                if (_isDisposed || IsConnected) return;
            }

            try
            {
                Console.WriteLine($"尝试重新连接: {DateTime.Now}");
                await _mqttClient.ConnectAsync(_options, CancellationToken.None);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"重连失败: {ex.Message}");
                // 启动下一次重连定时器
                if (!_isDisposed)
                    _reconnectTimer.Start();
            }
        }

        private async Task ResubscribeTopics()
        {
            // 这里可以重新订阅之前的主题
            // 默认订阅设备状态主题
            await SubscribeAsync("devices/status/+");
        }

        public async Task ConnectAsync()
        {
            if (!IsConnected)
            {
                try
                {
                    await _mqttClient.ConnectAsync(_options, CancellationToken.None);
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"连接失败: {ex.Message}");
                    // 启动重连定时器
                    _reconnectTimer.Start();
                    throw;
                }
            }
        }

        public async Task DisconnectAsync()
        {
            if (IsConnected)
            {
                await _mqttClient.DisconnectAsync();
            }
        }

        public async Task SubscribeAsync(string topic)
        {
            if (IsConnected)
            {
                var topicFilter = new MqttTopicFilter
                {
                    Topic = topic,
                    QualityOfServiceLevel = MqttQualityOfServiceLevel.AtLeastOnce
                };

                await _mqttClient.SubscribeAsync(topicFilter);
                Console.WriteLine($"已订阅主题: {topic}");
            }
        }

        public async Task UnsubscribeAsync(string topic)
        {
            if (IsConnected)
            {
                await _mqttClient.UnsubscribeAsync(topic);
                Console.WriteLine($"已取消订阅主题: {topic}");
            }
        }

        public async Task PublishAsync(string topic, string payload)
        {
            if (IsConnected)
            {
                var message = new MqttApplicationMessage
                {
                    Topic = topic,
                    PayloadSegment = Encoding.UTF8.GetBytes(payload),
                    QualityOfServiceLevel = MqttQualityOfServiceLevel.AtLeastOnce,
                    Retain = false
                };

                await _mqttClient.PublishAsync(message);
                Console.WriteLine($"已发布消息到 {topic}: {payload}");
            }
        }

        private void OnConnectionStatusChanged(bool isConnected)
        {
            ConnectionStatusChanged?.Invoke(this, isConnected);
        }

        public void Dispose()
        {
            if (_isDisposed) return;

            _isDisposed = true;
            _reconnectTimer?.Stop();
            _reconnectTimer?.Dispose();

            if (IsConnected)
            {
                _mqttClient.DisconnectAsync().Wait();
            }

            _mqttClient?.Dispose();

            Console.WriteLine("MQTT客户端已释放");
        }
    }
}