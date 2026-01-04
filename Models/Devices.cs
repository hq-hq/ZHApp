// Devices.cs - 添加报警相关字段
using SqlSugar;
using System;

namespace ZHApp.Models
{
    [SugarTable("devices")]
    public class Devices : EntityBase
    {
        private string _deviceName;
        public string DeviceName
        {
            get => _deviceName;
            set => SetProperty(ref _deviceName, value);
        }

        private string _deviceNum;
        public string DeviceNum
        {
            get => _deviceNum;
            set => SetProperty(ref _deviceNum, value);
        }

        private int _deviceOnline;
        public int DeviceOnline
        {
            get => _deviceOnline;
            set => SetProperty(ref _deviceOnline, value);
        }

        // 报警相关
        private bool _hasAlarm;
        [SugarColumn(IsIgnore = true)] // 不存数据库，实时计算
        public bool HasAlarm
        {
            get => _hasAlarm;
            set => SetProperty(ref _hasAlarm, value);
        }

        private int _alarmLevel;
        [SugarColumn(IsIgnore = true)] // 不存数据库，实时计算
        public int AlarmLevel
        {
            get => _alarmLevel;
            set => SetProperty(ref _alarmLevel, value);
        }

        private string _alarmMessage;
        [SugarColumn(IsIgnore = true)] // 不存数据库，实时计算
        public string AlarmMessage
        {
            get => _alarmMessage;
            set => SetProperty(ref _alarmMessage, value);
        }

        // PLC配置
        private string _plcIpAddress;
        public string PlcIpAddress
        {
            get => _plcIpAddress;
            set => SetProperty(ref _plcIpAddress, value);
        }

        private int _plcPort;
        public int PlcPort
        {
            get => _plcPort;
            set => SetProperty(ref _plcPort, value);
        }

        // 摄像头配置
        private string _cameraIpAddress;
        public string CameraIpAddress
        {
            get => _cameraIpAddress;
            set => SetProperty(ref _cameraIpAddress, value);
        }

        private int _cameraPort;
        public int CameraPort
        {
            get => _cameraPort;
            set => SetProperty(ref _cameraPort, value);
        }

        private string _cameraUsername;
        public string CameraUsername
        {
            get => _cameraUsername;
            set => SetProperty(ref _cameraUsername, value);
        }

        private string _cameraPassword;
        public string CameraPassword
        {
            get => _cameraPassword;
            set => SetProperty(ref _cameraPassword, value);
        }

        // 设备位置
        private string _location;
        public string Location
        {
            get => _location;
            set => SetProperty(ref _location, value);
        }

        private DateTime? _lastOnlineTime;
        public DateTime? LastOnlineTime
        {
            get => _lastOnlineTime;
            set => SetProperty(ref _lastOnlineTime, value);
        }

        private DateTime? _lastOfflineTime;
        public DateTime? LastOfflineTime
        {
            get => _lastOfflineTime;
            set => SetProperty(ref _lastOfflineTime, value);
        }

        private int _totalOnlineMinutes;
        public int TotalOnlineMinutes
        {
            get => _totalOnlineMinutes;
            set => SetProperty(ref _totalOnlineMinutes, value);
        }
    }
}