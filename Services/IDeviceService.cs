// IDeviceService.cs
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using ZHApp.Helpers;
using ZHApp.Models;

namespace ZHApp.Services
{
    public interface IDeviceService
    {
        // 事件
        event EventHandler<DeviceStatusChangedEventArgs> DeviceStatusChanged;
        event EventHandler<DeviceRealTimeData> DeviceDataUpdated;

        // 统计信息
        int OnlineCount { get; }
        int TotalCount { get; }
        int OfflineCount { get; }

        // 报警相关方法（新增）
        Task<int> GetAlarmCountAsync();
        Task<Dictionary<string, AlarmInfo>> GetAlarmDevicesAsync(); // 新增
        Task<List<DeviceAlarmHistory>> GetActiveAlarmsAsync(); // 新增：获取活跃报警
        Task<List<DeviceAlarmHistory>> GetAlarmHistoryAsync(string deviceNum, DateTime? startTime = null, DateTime? endTime = null); // 新增：报警历史

        // 设备管理
        Task InitializeDevicesAsync();
        Task RefreshFromDatabaseAsync();

        // 设备列表
        Task<List<DeviceItem>> GetDeviceListAsync();
        Task<PagedResult<DeviceItem>> GetDeviceListPagedAsync(PageRequest request);

        // 设备数据
        Task<DeviceRealTimeData> GetDeviceDataAsync(string deviceNum);

        // 报警处理（新增）
        Task<bool> AcknowledgeAlarmAsync(string deviceNum, string alarmCode, string acknowledgedBy);
        Task<bool> ResolveAlarmAsync(string deviceNum, string alarmCode, string resolvedBy, string resolutionNotes);

        // 监控控制
        Task StartMonitoringAsync();
        Task StopMonitoringAsync();
        Task SubscribeDeviceDataAsync(string deviceNum);
        Task UnsubscribeDeviceDataAsync(string deviceNum);

        // 阈值检查（新增）
        Task<bool> CheckParameterThreshold(string deviceNum, string parameterCode, decimal value);
    }

    // 定义 AlarmInfo 类（确保是 public）
    public class AlarmInfo
    {
        public bool HasAlarm { get; set; }
        public int AlarmLevel { get; set; }
        public string AlarmMessage { get; set; }
        public string AlarmCode { get; set; }
        public DateTime AlarmTime { get; set; }
    }

    public class DeviceStatusChangedEventArgs : EventArgs
    {
        public string DeviceNum { get; set; }
        public bool IsOnline { get; set; }
        public DateTime Timestamp { get; set; }
        public string StatusMessage { get; set; }
    }
}