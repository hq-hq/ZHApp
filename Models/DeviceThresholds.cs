using SqlSugar;
using System;

namespace ZHApp.Models
{
    [SugarTable("DeviceThresholds")]
    public class DeviceThresholds : EntityBase
    {
        [SugarColumn(Length = 50, IsNullable = false, DefaultValue = "修井机")]
        public string DeviceType { get; set; } = "修井机";

        [SugarColumn(Length = 50, IsNullable = false)]
        public string ParameterCode { get; set; }

        [SugarColumn(Length = 100, IsNullable = false)]
        public string ParameterName { get; set; }

        public decimal? MinValue { get; set; }
        public decimal? MaxValue { get; set; }
        public decimal? WarningMin { get; set; }
        public decimal? WarningMax { get; set; }
        public decimal? NormalMin { get; set; }
        public decimal? NormalMax { get; set; }

        [SugarColumn(Length = 20)]
        public string Unit { get; set; }

        [SugarColumn(Length = 200)]
        public string Description { get; set; }

        public bool IsEnabled { get; set; } = true;

        // 计算属性
        [SugarColumn(IsIgnore = true)]
        public string ValueRangeText
        {
            get
            {
                if (NormalMin.HasValue && NormalMax.HasValue)
                    return $"{NormalMin.Value} ~ {NormalMax.Value} {Unit}";
                if (MinValue.HasValue && MaxValue.HasValue)
                    return $"{MinValue.Value} ~ {MaxValue.Value} {Unit}";
                return "未设置";
            }
        }

        [SugarColumn(IsIgnore = true)]
        public string WarningRangeText
        {
            get
            {
                if (WarningMin.HasValue && WarningMax.HasValue)
                    return $"{WarningMin.Value} ~ {WarningMax.Value} {Unit}";
                return "未设置";
            }
        }
    }
}