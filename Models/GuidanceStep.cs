// GuidanceStep.cs - 指导步骤表
using SqlSugar;
using System;

namespace ZHApp.Models
{
    [SugarTable("GuidanceStep")]
    public class GuidanceStep : EntityBase
    {
        [SugarColumn(IsNullable = false)]
        public int GuidanceId { get; set; }  // RemoteGuidance的外键

        // 步骤序号
        public int StepNumber { get; set; }

        // 步骤标题
        public string StepTitle { get; set; }

        // 操作说明
        [SugarColumn(Length = 2000)]
        public string Instruction { get; set; }

        // 操作位置/设备
        public string OperationLocation { get; set; }

        // 操作对象（按钮、开关、仪表等）
        public string OperationTarget { get; set; }

        // 操作方式（按下、旋转、查看、调整等）
        public string OperationMethod { get; set; }

        // 预期结果
        public string ExpectedResult { get; set; }

        // 注意事项
        public string Notes { get; set; }

        // 参考图片（base64或路径）
        public string ReferenceImage { get; set; }

        // 是否关键步骤
        public bool IsCritical { get; set; } = false;
    }
}