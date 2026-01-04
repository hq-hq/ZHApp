// Messages/DeviceDetailMessage.cs
using CommunityToolkit.Mvvm.Messaging.Messages;

namespace ZHApp.Messages
{
    public class DeviceDetailMessage : ValueChangedMessage<string>
    {
        public DeviceDetailMessage(string deviceNum) : base(deviceNum)
        {
        }
    }
}