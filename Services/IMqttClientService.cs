using System;
using System.Threading.Tasks;

namespace ZHApp.Services
{
    public interface IMqttClientService
    {
        bool IsConnected { get; }
        event EventHandler<MqttMessageEventArgs> MessageReceived;
        event EventHandler<bool> ConnectionStatusChanged;

        Task ConnectAsync();
        Task DisconnectAsync();
        Task SubscribeAsync(string topic);
        Task UnsubscribeAsync(string topic);
        Task PublishAsync(string topic, string payload);
    }

    public class MqttMessageEventArgs : EventArgs
    {
        public string Topic { get; set; }
        public string Payload { get; set; }
        public DateTime Timestamp { get; set; }
    }
}