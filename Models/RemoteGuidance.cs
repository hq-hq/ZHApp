using SqlSugar;
using System;

namespace ZHApp.Models
{
    [SugarTable("RemoteGuidance")]
    public class RemoteGuidance : EntityBase
    {
        [SugarColumn(IsNullable = false)]
        public string DeviceNum { get; set; }

        public string GuidanceType { get; set; }

        // 新增字段
        [SugarColumn(Length = 50, DefaultValue = "日常")]
        public string Category { get; set; } = "日常"; // 机械、电气、液压、日常、安全

        [SugarColumn(Length = 50)]
        public string PrimaryCategory { get; set; }  // 主要分类：机械、电气、液压

        [SugarColumn(Length = 200)]
        public string Tags { get; set; }  // 标签，逗号分隔，如"液压系统,油路,泵"

        [SugarColumn(DefaultValue = "0")]
        public bool HasVideo { get; set; } = false;

        [SugarColumn(DefaultValue = "0")]
        public bool HasImages { get; set; } = false;

        public string Title { get; set; }
        public string Scenario { get; set; }
        public string SafetyWarning { get; set; }
        public string RequiredTools { get; set; }

        [SugarColumn(DefaultValue = "启用")]
        public string Status { get; set; } = "启用";

        public string CreatedBy { get; set; }
        public DateTime LastUpdated { get; set; } = DateTime.Now;

        // 新增扩展字段
        [SugarColumn(DefaultValue = "30")]
        public int EstimatedTime { get; set; } = 30; // 预计耗时（分钟）

        [SugarColumn(Length = 20, DefaultValue = "中等")]
        public string DifficultyLevel { get; set; } = "中等"; // 简单、中等、复杂

        [SugarColumn(Length = 500)]
        public string RelatedFaultCodes { get; set; } // 关联故障代码，逗号分隔

        [SugarColumn(Length = 200)]
        public string ApplicableModels { get; set; } // 适用机型

        // 计算属性
        [SugarColumn(IsIgnore = true)]
        public string DifficultyIcon => DifficultyLevel switch
        {
            "简单" => "🌟",
            "中等" => "⭐⭐",
            "复杂" => "⭐⭐⭐",
            _ => "⭐"
        };

        [SugarColumn(IsIgnore = true)]
        public string CategoryIcon => Category switch
        {
            "机械" => "🔧",
            "电气" => "⚡",
            "液压" => "💧",
            "安全" => "🛡️",
            _ => "📋"
        };
    }
}