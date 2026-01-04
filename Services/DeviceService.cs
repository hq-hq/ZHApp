// DeviceService.cs
using CommunityToolkit.Mvvm.Messaging;
using Dm;
using Newtonsoft.Json;
using SqlSugar;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ZHApp.Helpers;
using ZHApp.Models;

namespace ZHApp.Services
{
    public class DeviceService : IDeviceService, IDisposable
    {
        private readonly IMqttClientService _mqttClient;
        private readonly SqlSugarScope _db;
        private readonly ConcurrentDictionary<string, DeviceRealTimeData> _dataCache = new();
        private readonly ConcurrentDictionary<string, bool> _statusCache = new();
        private readonly HashSet<string> _subscribedDevices = new();
        private bool _isMonitoring = false;

        public event EventHandler<DeviceStatusChangedEventArgs> DeviceStatusChanged;
        public event EventHandler<DeviceRealTimeData> DeviceDataUpdated;

        public int OnlineCount => _statusCache.Count(kvp => kvp.Value);
        public int TotalCount => _statusCache.Count;
        public int OfflineCount => TotalCount - OnlineCount;

        public DeviceService(IMqttClientService mqttClient)
        {
            _mqttClient = mqttClient;
            _db = SqlSugarHelper.Db;

            // 订阅MQTT消息
            _mqttClient.MessageReceived += OnMqttMessageReceived;
        }

        public async Task InitializeDevicesAsync()
        {
            Console.WriteLine("=== DeviceService: 初始化设备 ===");

            try
            {
                // 1. 清除现有的缓存
                _statusCache.Clear();
                _dataCache.Clear();
                _alarmCache.Clear();
                _subscribedDevices.Clear();

                Console.WriteLine("已清除设备缓存");

                // 2. 从数据库加载设备列表
                var devices = await _db.Queryable<Devices>().ToListAsync();
                Console.WriteLine($"从数据库加载了 {devices.Count} 台设备");

                foreach (var device in devices)
                {
                    // 3. 设置初始状态（从数据库的 DeviceOnline 字段）
                    bool isOnline = device.DeviceOnline == 1;
                    _statusCache[device.DeviceNum] = isOnline;

                    Console.WriteLine($"设备 {device.DeviceNum}: 数据库状态 = {device.DeviceOnline}, 缓存状态 = {isOnline}");
                }

                // 4. 获取最新的实时数据状态
                await RefreshRealtimeStatusFromDatabase();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"初始化设备失败: {ex.Message}");
                throw;
            }
        }

        // 新增方法：从数据库刷新实时状态
        private async Task RefreshRealtimeStatusFromDatabase()
        {
            try
            {
                Console.WriteLine("正在从数据库刷新实时状态...");

                // 获取每个设备的最新状态
                foreach (var deviceNum in _statusCache.Keys.ToList())
                {
                    var latestData = await _db.Queryable<DeviceRealtimeHistory>()
                        .Where(h => h.DeviceNum == deviceNum)
                        .OrderByDescending(h => h.RecordTime)
                        .FirstAsync();

                    if (latestData != null)
                    {
                        // 更新数据缓存
                        var realTimeData = new DeviceRealTimeData
                        {
                            DeviceNum = deviceNum,
                            WindSpeed = latestData.WindSpeed,
                            HookHeight = latestData.HookHeight,
                            HookLoad = latestData.HookLoad,
                            HookSpeed = latestData.HookSpeed,
                            NetworkVoltage = latestData.NetworkVoltage,
                            PowerConsumption = latestData.PowerConsumption,
                            HasAlarm = latestData.HasAlarm,
                            AlarmCode = latestData.AlarmCode,
                            AlarmMessage = latestData.AlarmMessage,
                            AlarmLevel = latestData.AlarmLevel,
                            Status = latestData.Status,
                            UpdateTime = latestData.RecordTime
                        };

                        _dataCache[deviceNum] = realTimeData;

                        // 更新报警缓存
                        _alarmCache[deviceNum] = new AlarmInfo
                        {
                            HasAlarm = latestData.HasAlarm,
                            AlarmLevel = latestData.AlarmLevel,
                            AlarmMessage = latestData.AlarmMessage
                        };

                        Console.WriteLine($"设备 {deviceNum} 的实时数据已更新");
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"刷新实时状态失败: {ex.Message}");
            }
        }

        public async Task RefreshFromDatabaseAsync()
        {
            Console.WriteLine("=== DeviceService: 从数据库刷新 ===");

            try
            {
                // 1. 重新从数据库加载设备
                var devices = await _db.Queryable<Devices>().ToListAsync();
                Console.WriteLine($"重新加载了 {devices.Count} 台设备");

                // 2. 更新状态缓存
                foreach (var device in devices)
                {
                    bool isOnline = device.DeviceOnline == 1;
                    _statusCache[device.DeviceNum] = isOnline;

                    Console.WriteLine($"更新设备 {device.DeviceNum} 状态: {isOnline}");
                }

                // 3. 刷新实时数据
                await RefreshRealtimeStatusFromDatabase();

                Console.WriteLine("设备刷新完成");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"刷新设备数据失败: {ex.Message}");
                throw;
            }
        }

        public async Task<List<DeviceItem>> GetDeviceListAsync()
        {
            // 1. 先查询数据库数据
            var devices = await _db.Queryable<Devices>()
                .Select(d => new
                {
                    d.Id,
                    d.DeviceNum,
                    d.DeviceName,
                    d.UpdateTime
                })
                .ToListAsync();

            // 2. 在内存中处理状态
            var result = devices.Select(d => new DeviceItem
            {
                Id = d.Id,
                DeviceNum = d.DeviceNum,
                DeviceName = d.DeviceName,
                UpdateTime = d.UpdateTime,
                DeviceOnline = _statusCache.TryGetValue(d.DeviceNum, out bool isOnline) && isOnline
                    ? "在线" : "离线"
            }).ToList();

            return result;
        }

        public async Task<DeviceRealTimeData> GetDeviceDataAsync(string deviceNum)
        {
            // 先从缓存获取
            if (_dataCache.TryGetValue(deviceNum, out var cachedData))
            {
                return cachedData;
            }

            // 从数据库获取最近的历史数据
            var history = await _db.Queryable<DeviceRealtimeHistory>()
                .Where(h => h.DeviceNum == deviceNum)
                .OrderByDescending(h => h.RecordTime)
                .FirstAsync();

            if (history != null)
            {
                return new DeviceRealTimeData
                {
                    DeviceNum = deviceNum,
                    WindSpeed = history.WindSpeed,
                    HookHeight = history.HookHeight,
                    HookLoad = history.HookLoad,
                    HookSpeed = history.HookSpeed,
                    NetworkVoltage = history.NetworkVoltage,
                    PowerConsumption = history.PowerConsumption,
                    HasAlarm = history.HasAlarm,
                    AlarmCode = history.AlarmCode,
                    AlarmMessage = history.AlarmMessage,
                    AlarmLevel = history.AlarmLevel,
                    Status = history.Status,
                    UpdateTime = history.UpdateTime
                };
            }

            return null;
        }

        public async Task<PagedResult<DeviceItem>> GetDeviceListPagedAsync(PageRequest request)
        {
            // 强制只显示在线设备
            request.StatusFilter = "online";

            var query = _db.Queryable<Devices>()
                .Select(d => new DeviceItem
                {
                    Id = d.Id,
                    DeviceNum = d.DeviceNum,
                    DeviceName = d.DeviceName,
                    Location = d.Location,
                    UpdateTime = d.UpdateTime
                });

            // 搜索条件
            if (!string.IsNullOrEmpty(request.SearchText))
            {
                query.Where(d => d.DeviceNum.Contains(request.SearchText) ||
                               d.DeviceName.Contains(request.SearchText) ||
                               d.Location.Contains(request.SearchText));
            }

            // 强制只查询在线设备
            var onlineDevices = _statusCache.Where(kvp => kvp.Value).Select(kvp => kvp.Key);
            query.Where(d => onlineDevices.Contains(d.DeviceNum));

            // 报警过滤
            if (request.HasAlarm.HasValue)
            {
                var alarmDevices = _alarmCache.Where(kvp => kvp.Value.HasAlarm).Select(kvp => kvp.Key);
                if (request.HasAlarm.Value)
                {
                    query.Where(d => alarmDevices.Contains(d.DeviceNum));
                }
                else
                {
                    query.Where(d => !alarmDevices.Contains(d.DeviceNum));
                }
            }

            // 排序
            if (!string.IsNullOrEmpty(request.SortField))
            {
                if (request.SortDescending)
                    query.OrderBy($"{request.SortField} desc");
                else
                    query.OrderBy(request.SortField);
            }
            else
            {
                query.OrderBy("Id desc");
            }

            // 分页查询
            var totalCount = await query.CountAsync();
            var devices = await query
                .ToPageListAsync(request.PageIndex, request.PageSize);

            // 设置实时状态和报警信息
            foreach (var device in devices)
            {
                device.DeviceOnline = "在线"; // 所有设备都是在线状态

                if (_alarmCache.TryGetValue(device.DeviceNum, out var alarmInfo))
                {
                    device.HasAlarm = alarmInfo.HasAlarm;
                    device.AlarmLevel = alarmInfo.AlarmLevel;
                    device.AlarmMessage = alarmInfo.AlarmMessage;
                }
            }

            return new PagedResult<DeviceItem>(devices, totalCount, request.PageIndex, request.PageSize);
        }

        public async Task<int> GetAlarmCountAsync()
        {
            try
            {
                // 计算缓存中有报警的设备数量
                return _alarmCache.Count(kvp => kvp.Value.HasAlarm);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"获取报警数量失败: {ex.Message}");
                return 0;
            }
        }

        // 添加方法：获取设备报警信息
        public async Task<Dictionary<string, AlarmInfo>> GetAlarmDevicesAsync()
        {
            try
            {
                var alarmDevices = new Dictionary<string, AlarmInfo>();

                // 从缓存获取报警设备
                foreach (var kvp in _alarmCache)
                {
                    if (kvp.Value.HasAlarm)
                    {
                        alarmDevices[kvp.Key] = kvp.Value;
                    }
                }

                return alarmDevices;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"获取报警设备失败: {ex.Message}");
                return new Dictionary<string, AlarmInfo>();
            }
        }

        // 获取活跃报警（从数据库）
        public async Task<List<DeviceAlarmHistory>> GetActiveAlarmsAsync()
        {
            try
            {
                return await _db.Queryable<DeviceAlarmHistory>()
                    .Where(a => a.Status == "ACTIVE")
                    .OrderByDescending(a => a.StartTime)
                    .ToListAsync();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"获取活跃报警失败: {ex.Message}");
                return new List<DeviceAlarmHistory>();
            }
        }
        // 获取设备报警历史
        public async Task<List<DeviceAlarmHistory>> GetAlarmHistoryAsync(string deviceNum, DateTime? startTime = null, DateTime? endTime = null)
        {
            try
            {
                var query = _db.Queryable<DeviceAlarmHistory>()
                    .Where(a => a.DeviceNum == deviceNum);

                if (startTime.HasValue)
                {
                    query = query.Where(a => a.StartTime >= startTime.Value);
                }

                if (endTime.HasValue)
                {
                    query = query.Where(a => a.StartTime <= endTime.Value);
                }

                return await query
                    .OrderByDescending(a => a.StartTime)
                    .ToListAsync();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"获取报警历史失败: {ex.Message}");
                return new List<DeviceAlarmHistory>();
            }
        }

        // 确认报警
        public async Task<bool> AcknowledgeAlarmAsync(string deviceNum, string alarmCode, string acknowledgedBy)
        {
            try
            {
                var result = await _db.Updateable<DeviceAlarmHistory>()
                    .SetColumns(a => new DeviceAlarmHistory
                    {
                        Status = "ACKNOWLEDGED",
                        AcknowledgedBy = acknowledgedBy,
                        AcknowledgedTime = DateTime.Now,
                        UpdateTime = DateTime.Now
                    })
                    .Where(a => a.DeviceNum == deviceNum && a.AlarmCode == alarmCode && a.Status == "ACTIVE")
                    .ExecuteCommandAsync();

                return result > 0;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"确认报警失败: {ex.Message}");
                return false;
            }
        }

        // 解决报警
        public async Task<bool> ResolveAlarmAsync(string deviceNum, string alarmCode, string resolvedBy, string resolutionNotes)
        {
            try
            {
                var result = await _db.Updateable<DeviceAlarmHistory>()
                    .SetColumns(a => new DeviceAlarmHistory
                    {
                        Status = "RESOLVED",
                        EndTime = DateTime.Now,
                        ResolvedBy = resolvedBy,
                        ResolvedTime = DateTime.Now,
                        ResolutionNotes = resolutionNotes,
                        UpdateTime = DateTime.Now
                    })
                    .Where(a => a.DeviceNum == deviceNum && a.AlarmCode == alarmCode && a.Status == "ACTIVE")
                    .ExecuteCommandAsync();

                return result > 0;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"解决报警失败: {ex.Message}");
                return false;
            }
        }

        // 参数阈值检查
        public async Task<bool> CheckParameterThreshold(string deviceNum, string parameterCode, decimal value)
        {
            try
            {
                // 获取参数阈值
                var threshold = await _db.Queryable<DeviceThresholds>()
                    .FirstAsync(t => t.ParameterCode == parameterCode && t.IsEnabled);

                if (threshold == null)
                    return true; // 没有阈值设置，认为正常

                // 检查是否超出范围
                if (value < threshold.MinValue || value > threshold.MaxValue)
                {
                    // 记录严重报警
                    await RecordAlarmAsync(deviceNum, parameterCode, value, threshold, 2);
                    return false;
                }
                else if (value < threshold.WarningMin || value > threshold.WarningMax)
                {
                    // 记录警告报警
                    await RecordAlarmAsync(deviceNum, parameterCode, value, threshold, 1);
                    return false;
                }

                return true;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"检查参数阈值失败: {ex.Message}");
                return true; // 出错时认为正常
            }
        }

        // 私有方法：记录报警到数据库
        private async Task RecordAlarmAsync(string deviceNum, string parameterCode, decimal value, DeviceThresholds threshold, int alarmLevel)
        {
            try
            {
                var alarmMessage = alarmLevel == 2
                    ? $"{threshold.ParameterName} {value}{threshold.Unit} 超出安全范围 ({threshold.MinValue}-{threshold.MaxValue}{threshold.Unit})"
                    : $"{threshold.ParameterName} {value}{threshold.Unit} 超出警告范围 ({threshold.WarningMin}-{threshold.WarningMax}{threshold.Unit})";

                var alarmCode = $"T{parameterCode.ToUpper()}{(alarmLevel == 2 ? "S" : "W")}"; // T开头表示阈值报警，S严重，W警告

                // 检查是否已有相同活跃报警
                var existingAlarm = await _db.Queryable<DeviceAlarmHistory>()
                    .FirstAsync(a => a.DeviceNum == deviceNum &&
                                   a.AlarmCode == alarmCode &&
                                   a.Status == "ACTIVE");

                if (existingAlarm == null)
                {
                    // 插入新报警记录
                    var alarmHistory = new DeviceAlarmHistory
                    {
                        DeviceNum = deviceNum,
                        AlarmCode = alarmCode,
                        AlarmMessage = alarmMessage,
                        AlarmLevel = alarmLevel,
                        StartTime = DateTime.Now,
                        Status = "ACTIVE"
                    };

                    await _db.Insertable(alarmHistory).ExecuteCommandAsync();
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"记录报警失败: {ex.Message}");
            }
        }

        // 报警信息缓存
        private readonly ConcurrentDictionary<string, AlarmInfo> _alarmCache = new();

       

        public async Task StartMonitoringAsync()
        {
            if (!_isMonitoring)
            {
                _isMonitoring = true;
                await _mqttClient.ConnectAsync();
                await _mqttClient.SubscribeAsync("devices/status/+");
            }
        }

        public async Task StopMonitoringAsync()
        {
            if (_isMonitoring)
            {
                _isMonitoring = false;
                await _mqttClient.UnsubscribeAsync("devices/status/+");
            }
        }

        public async Task SubscribeDeviceDataAsync(string deviceNum)
        {
            if (_subscribedDevices.Add(deviceNum))
            {
                await _mqttClient.SubscribeAsync($"devices/data/{deviceNum}");
            }
        }

        public async Task UnsubscribeDeviceDataAsync(string deviceNum)
        {
            if (_subscribedDevices.Remove(deviceNum))
            {
                await _mqttClient.UnsubscribeAsync($"devices/data/{deviceNum}");
            }
        }

        private async void OnMqttMessageReceived(object sender, MqttMessageEventArgs e)
        {
            try
            {
                if (e.Topic.StartsWith("devices/"))
                {
                    var parts = e.Topic.Split('/');
                    if (parts.Length >= 3)
                    {
                        string deviceNum = parts[2];

                        if (parts[1] == "status")
                        {
                            await ProcessStatusMessage(deviceNum, e.Payload);
                        }
                        else if (parts[1] == "data")
                        {
                            await ProcessDataMessage(deviceNum, e.Payload);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"处理MQTT消息失败: {ex.Message}");
            }
        }

        private async Task ProcessStatusMessage(string deviceNum, string payload)
        {
            try
            {
                var status = JsonConvert.DeserializeObject<DeviceStatusMessage>(payload);
                if (status != null)
                {
                    bool wasOnline = _statusCache.GetOrAdd(deviceNum, false);
                    bool nowOnline = status.IsOnline;

                    // 更新缓存
                    _statusCache[deviceNum] = nowOnline;

                    // 触发状态变更事件
                    DeviceStatusChanged?.Invoke(this, new DeviceStatusChangedEventArgs
                    {
                        DeviceNum = deviceNum,
                        IsOnline = nowOnline,
                        Timestamp = DateTime.Now,
                        StatusMessage = status.Message
                    });

                    // 更新数据库（异步，避免阻塞）
                    _ = Task.Run(async () =>
                    {
                        await UpdateDeviceStatusInDatabase(deviceNum, nowOnline);
                    });
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"处理状态消息失败: {ex.Message}");
            }
        }

        private async Task UpdateDeviceStatusInDatabase(string deviceNum, bool isOnline)
        {
            try
            {
                var now = DateTime.Now;

                // 更新设备表
                await _db.Updateable<Devices>()
                    .SetColumns(d => new Devices
                    {
                        DeviceOnline = isOnline ? 1 : 0,
                        UpdateTime = now
                    })
                    .Where(d => d.DeviceNum == deviceNum)
                    .ExecuteCommandAsync();

                // 记录状态历史
                await _db.Insertable(new DeviceStatusHistory
                {
                    DeviceNum = deviceNum,
                    Status = isOnline ? 1 : 0,
                    StatusMessage = isOnline ? "设备上线" : "设备离线",
                    ChangeTime = now
                }).ExecuteCommandAsync();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"更新数据库状态失败: {ex.Message}");
            }
        }

        private async Task ProcessDataMessage(string deviceNum, string payload)
        {
            try
            {
                var data = JsonConvert.DeserializeObject<DeviceDataPayload>(payload);
                if (data != null)
                {
                    var realTimeData = new DeviceRealTimeData
                    {
                        DeviceNum = deviceNum,
                        WindSpeed = data.WindSpeed,
                        HookHeight = data.HookHeight,
                        HookLoad = data.HookLoad,
                        HookSpeed = data.HookSpeed,
                        NetworkVoltage = data.NetworkVoltage,
                        PowerConsumption = data.PowerConsumption,
                        HasAlarm = data.HasAlarm,
                        AlarmCode = data.AlarmCode,
                        AlarmMessage = data.AlarmMessage,
                        AlarmLevel = data.AlarmLevel,
                        Status = data.Status,
                        UpdateTime = DateTime.Now
                    };

                    // 更新缓存
                    _dataCache[deviceNum] = realTimeData;

                    // 更新报警缓存
                    _alarmCache[deviceNum] = new AlarmInfo
                    {
                        HasAlarm = data.HasAlarm,
                        AlarmLevel = data.AlarmLevel,
                        AlarmMessage = data.AlarmMessage
                    };

                    // 触发数据更新事件
                    DeviceDataUpdated?.Invoke(this, realTimeData);

                    // 保存到数据库
                    _ = Task.Run(async () =>
                    {
                        await SaveRealtimeDataToDatabase(realTimeData);
                    });
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"处理数据消息失败: {ex.Message}");
            }
        }

        private async Task SaveRealtimeDataToDatabase(DeviceRealTimeData data)
        {
            try
            {
                await _db.Insertable(new DeviceRealtimeHistory
                {
                    DeviceNum = data.DeviceNum,
                    WindSpeed = data.WindSpeed,
                    HookHeight = data.HookHeight,
                    HookLoad = data.HookLoad,
                    HookSpeed = data.HookSpeed,
                    NetworkVoltage = data.NetworkVoltage,
                    PowerConsumption = data.PowerConsumption,
                    HasAlarm = data.HasAlarm,
                    AlarmCode = data.AlarmCode,
                    AlarmMessage = data.AlarmMessage,
                    AlarmLevel = data.AlarmLevel,
                    Status = data.Status,
                    RecordTime = data.UpdateTime
                }).ExecuteCommandAsync();

                // 清理旧数据（保持最近7天）
                var cutoffTime = DateTime.Now.AddDays(-7);
                await _db.Deleteable<DeviceRealtimeHistory>()
                    .Where(h => h.RecordTime < cutoffTime)
                    .ExecuteCommandAsync();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"保存实时数据到数据库失败: {ex.Message}");
            }
        }

        public async Task SendControlCommandAsync(string deviceNum, string command, object parameters)
        {
            var message = new
            {
                Command = command,
                Parameters = parameters,
                Timestamp = DateTime.Now,
                Source = "ZHApp"
            };

            var payload = JsonConvert.SerializeObject(message);
            await _mqttClient.PublishAsync($"devices/control/{deviceNum}", payload);
        }

        public void Dispose()
        {
            _mqttClient.MessageReceived -= OnMqttMessageReceived;
        }
    }

    // 消息模型
    public class DeviceStatusMessage
    {
        public bool IsOnline { get; set; }
        public string Message { get; set; }
        public DateTime Timestamp { get; set; }
    }

    // 修改消息模型
    public class DeviceDataPayload
    {
        // 修井机参数
        public decimal WindSpeed { get; set; }
        public decimal HookHeight { get; set; }
        public decimal HookLoad { get; set; }
        public decimal HookSpeed { get; set; }
        public decimal NetworkVoltage { get; set; }
        public decimal PowerConsumption { get; set; }

        // 报警信息
        public bool HasAlarm { get; set; }
        public string AlarmCode { get; set; }
        public string AlarmMessage { get; set; }
        public int AlarmLevel { get; set; }
        public string Status { get; set; }
    }
}