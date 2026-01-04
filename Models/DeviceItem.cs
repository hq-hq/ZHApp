// DeviceItem.cs - 添加报警显示
using CommunityToolkit.Mvvm.ComponentModel;
using System;

namespace ZHApp.Models
{
    public class DeviceItem : ObservableObject
    {
        private int _id;
        public int Id
        {
            get => _id;
            set => SetProperty(ref _id, value);
        }

        private string _deviceNum;
        public string DeviceNum
        {
            get => _deviceNum;
            set => SetProperty(ref _deviceNum, value);
        }

        private string _deviceName;
        public string DeviceName
        {
            get => _deviceName;
            set => SetProperty(ref _deviceName, value);
        }

        private string _deviceOnline;
        public string DeviceOnline
        {
            get => _deviceOnline;
            set => SetProperty(ref _deviceOnline, value);
        }

        private DateTime? _updateTime;
        public DateTime? UpdateTime
        {
            get => _updateTime;
            set => SetProperty(ref _updateTime, value);
        }

        // 报警相关
        private bool _hasAlarm;
        public bool HasAlarm
        {
            get => _hasAlarm;
            set => SetProperty(ref _hasAlarm, value);
        }

        private int _alarmLevel;
        public int AlarmLevel
        {
            get => _alarmLevel;
            set => SetProperty(ref _alarmLevel, value);
        }

        private string _alarmMessage;
        public string AlarmMessage
        {
            get => _alarmMessage;
            set => SetProperty(ref _alarmMessage, value);
        }

        // 在 DeviceItem 类中添加
        private string _faultCode;
        public string FaultCode
        {
            get => _faultCode;
            set => SetProperty(ref _faultCode, value);
        }

        private string _location;
        public string Location
        {
            get => _location;
            set => SetProperty(ref _location, value);
        }

        // 更新报警信息显示
        public string AlarmDisplayText
        {
            get
            {
                if (HasAlarm)
                {
                    if (!string.IsNullOrEmpty(FaultCode))
                        return $"{FaultCode}: {AlarmMessage}";
                    return AlarmMessage;
                }
                return "正常";
            }
        }

        // 扩展属性
        public bool IsOnline => DeviceOnline == "在线";
        public string StatusIcon => IsOnline ? "✅" : "❌";
        public string AlarmIcon => HasAlarm ? "⚠️" : "✅";
        public string AlarmLevelText => AlarmLevel switch
        {
            0 => "正常",
            1 => "警告",
            2 => "严重",
            _ => "未知"
        };

        public string LastUpdateDisplay =>
            UpdateTime.HasValue ? UpdateTime.Value.ToString("MM-dd HH:mm") : "未知";
    }
}