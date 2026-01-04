// ICameraService.cs
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Windows.Media.Imaging;

namespace ZHApp.Services
{
    public interface ICameraService : IDisposable
    {
        bool IsConnected(string deviceNum);
        Task<bool> ConnectAsync(string deviceNum);
        Task DisconnectAsync(string deviceNum);
        Task<BitmapImage> GetSnapshotAsync(string deviceNum);
        event EventHandler<CameraFrameEventArgs> FrameReceived;
    }

    public class CameraFrameEventArgs : EventArgs
    {
        public string DeviceNum { get; set; }
        public BitmapImage Frame { get; set; }
        public DateTime Timestamp { get; set; }
    }
}