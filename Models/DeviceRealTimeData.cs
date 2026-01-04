// DeviceRealTimeData.cs - 修改为修井机参数
using CommunityToolkit.Mvvm.ComponentModel;
using System;

namespace ZHApp.Models
{
    public class DeviceRealTimeData : ObservableObject
    {
        private string _deviceNum;
        public string DeviceNum
        {
            get => _deviceNum;
            set => SetProperty(ref _deviceNum, value);
        }

        // 修井机核心参数
        private decimal _windSpeed;
        public decimal WindSpeed
        {
            get => _windSpeed;
            set => SetProperty(ref _windSpeed, value);
        }

        private decimal _hookHeight;
        public decimal HookHeight
        {
            get => _hookHeight;
            set => SetProperty(ref _hookHeight, value);
        }

        private decimal _hookLoad;
        public decimal HookLoad
        {
            get => _hookLoad;
            set => SetProperty(ref _hookLoad, value);
        }

        private decimal _hookSpeed;
        public decimal HookSpeed
        {
            get => _hookSpeed;
            set => SetProperty(ref _hookSpeed, value);
        }

        private decimal _networkVoltage;
        public decimal NetworkVoltage
        {
            get => _networkVoltage;
            set => SetProperty(ref _networkVoltage, value);
        }

        private decimal _powerConsumption;
        public decimal PowerConsumption
        {
            get => _powerConsumption;
            set => SetProperty(ref _powerConsumption, value);
        }

        // 报警信息
        private bool _hasAlarm;
        public bool HasAlarm
        {
            get => _hasAlarm;
            set => SetProperty(ref _hasAlarm, value);
        }

        private string _alarmCode;
        public string AlarmCode
        {
            get => _alarmCode;
            set => SetProperty(ref _alarmCode, value);
        }

        private string _alarmMessage;
        public string AlarmMessage
        {
            get => _alarmMessage;
            set => SetProperty(ref _alarmMessage, value);
        }

        private int _alarmLevel;
        public int AlarmLevel
        {
            get => _alarmLevel;
            set => SetProperty(ref _alarmLevel, value);
        }

        private string _status;
        public string Status
        {
            get => _status;
            set => SetProperty(ref _status, value);
        }

        private DateTime _updateTime;
        public DateTime UpdateTime
        {
            get => _updateTime;
            set => SetProperty(ref _updateTime, value);
        }

        // 显示属性
        public string WindSpeedDisplay => $"{WindSpeed:0.0} m/s";
        public string HookHeightDisplay => $"{HookHeight:0.0} m";
        public string HookLoadDisplay => $"{HookLoad:0.0} t";
        public string HookSpeedDisplay => $"{HookSpeed:0.2} m/s";
        public string NetworkVoltageDisplay => $"{NetworkVoltage:0.0} V";
        public string PowerConsumptionDisplay => $"{PowerConsumption:0.0} kWh";
        public string UpdateTimeDisplay => UpdateTime.ToString("yyyy-MM-dd HH:mm:ss");
        public string AlarmLevelDisplay => AlarmLevel switch
        {
            0 => "正常",
            1 => "警告",
            2 => "严重",
            _ => "未知"
        };
    }
}