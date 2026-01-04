// FaultCode.cs - 故障代码表
using SqlSugar;
using System;

namespace ZHApp.Models
{
    [SugarTable("FaultCodes")]
    public class FaultCode : EntityBase
    {
        private string _code;
        [SugarColumn(Length = 20, IsNullable = false)]
        public string Code
        {
            get => _code;
            set => SetProperty(ref _code, value);
        }  // 故障代码，如"E001", "F101"

        private string _name;
        [SugarColumn(Length = 100)]
        public string Name
        {
            get => _name;
            set => SetProperty(ref _name, value);
        } // 故障名称

        private string _description;
        [SugarColumn(Length = 500)]
        public string Description
        {
            get => _description;
            set => SetProperty(ref _description, value);
        } // 故障描述

        private string _severity;
        [SugarColumn(Length = 50)]
        public string Severity
        {
            get => _severity;
            set => SetProperty(ref _severity, value);
        } // 严重程度：高、中、低

        private string _possibleCauses;
        [SugarColumn(Length = 200)]
        public string PossibleCauses
        {
            get => _possibleCauses;
            set => SetProperty(ref _possibleCauses, value);
        }  // 可能原因

        [SugarColumn(IsNullable = true)]
        public int? RelatedGuidanceId { get; set; }  // 关联的维护指导ID

        [SugarColumn(Length = 50)]
        public string EquipmentType { get; set; }  // 设备类型


        [SugarColumn(Length = 50)]
        public string Category { get; set; }  // "机械", "电气", "液压", "综合"

        [SugarColumn(Length = 1000)]
        public string TroubleshootingSteps { get; set; }  // 故障排除步骤（JSON格式）

        [SugarColumn(Length = 20)]
        public string Status { get; set; } = "启用";  // 状态：启用、停用
    }
}