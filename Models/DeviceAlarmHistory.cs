using SqlSugar;
using System;

namespace ZHApp.Models
{
    [SugarTable("DeviceAlarmHistory")]
    public class DeviceAlarmHistory : EntityBase
    {
        [SugarColumn(Length = 50, IsNullable = false)]
        public string DeviceNum { get; set; }

        [SugarColumn(Length = 20, IsNullable = false)]
        public string AlarmCode { get; set; }

        [SugarColumn(Length = 500)]
        public string AlarmMessage { get; set; }

        [SugarColumn(ColumnDescription = "0:正常 1:警告 2:严重")]
        public int AlarmLevel { get; set; }

        [SugarColumn(IsNullable = false)]
        public DateTime StartTime { get; set; }

        [SugarColumn(IsNullable = true)]
        public DateTime? EndTime { get; set; }

        [SugarColumn(Length = 20, DefaultValue = "ACTIVE")]
        public string Status { get; set; } = "ACTIVE";

        [SugarColumn(Length = 50, IsNullable = true)]
        public string AcknowledgedBy { get; set; }

        [SugarColumn(IsNullable = true)]
        public DateTime? AcknowledgedTime { get; set; }

        [SugarColumn(Length = 50, IsNullable = true)]
        public string ResolvedBy { get; set; }

        [SugarColumn(IsNullable = true)]
        public DateTime? ResolvedTime { get; set; }

        public string ResolutionNotes { get; set; }

        // 计算属性（不存数据库）
        [SugarColumn(IsIgnore = true)]
        public string AlarmLevelText => AlarmLevel switch
        {
            0 => "正常",
            1 => "警告",
            2 => "严重",
            _ => "未知"
        };

        [SugarColumn(IsIgnore = true)]
        public string StatusText => Status switch
        {
            "ACTIVE" => "活跃",
            "ACKNOWLEDGED" => "已确认",
            "RESOLVED" => "已解决",
            _ => "未知"
        };

        [SugarColumn(IsIgnore = true)]
        public TimeSpan Duration =>
            EndTime.HasValue ? EndTime.Value - StartTime : DateTime.Now - StartTime;

        [SugarColumn(IsIgnore = true)]
        public string DurationText
        {
            get
            {
                var duration = Duration;
                if (duration.TotalHours >= 1)
                    return $"{(int)duration.TotalHours}小时{duration.Minutes}分";
                if (duration.TotalMinutes >= 1)
                    return $"{(int)duration.TotalMinutes}分{duration.Seconds}秒";
                return $"{duration.Seconds}秒";
            }
        }
    }
}