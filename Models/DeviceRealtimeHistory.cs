// DeviceRealtimeHistory.cs - 修改为修井机参数
using SqlSugar;
using System;

namespace ZHApp.Models
{
    [SugarTable("DeviceRealtimeHistory")]
    public class DeviceRealtimeHistory : EntityBase
    {
        [SugarColumn(IsNullable = false)]
        public string DeviceNum { get; set; }

        // 修井机核心参数
        public decimal WindSpeed { get; set; }           // 风速(m/s)
        public decimal HookHeight { get; set; }          // 大钩高度(m)
        public decimal HookLoad { get; set; }            // 大钩负载(t)
        public decimal HookSpeed { get; set; }           // 大钩速度(m/s)
        public decimal NetworkVoltage { get; set; }      // 网电电压(V)
        public decimal PowerConsumption { get; set; }    // 用电量(kWh)

        // 报警相关字段
        public bool HasAlarm { get; set; }               // 是否有报警
        public string AlarmCode { get; set; }            // 报警代码
        public string AlarmMessage { get; set; }         // 报警信息
        public int AlarmLevel { get; set; }              // 报警等级 0:正常 1:警告 2:严重

        // 设备状态
        public string Status { get; set; }               // 运行状态

        [SugarColumn(IsNullable = false)]
        public DateTime RecordTime { get; set; }
    }
}