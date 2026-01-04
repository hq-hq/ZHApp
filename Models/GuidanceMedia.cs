
using SqlSugar;
using System;

namespace ZHApp.Models
{
    [SugarTable("GuidanceMedia")]
    public class GuidanceMedia : EntityBase
    {
        [SugarColumn(IsNullable = false)]
        public int GuidanceId { get; set; }  // RemoteGuidance的外键

        [SugarColumn(IsNullable = false)]
        public int StepId { get; set; }  // GuidanceStep的外键，可为0表示整个指导的视频

        [SugarColumn(Length = 50)]
        public string MediaType { get; set; }  // "image", "video", "document"

        [SugarColumn(Length = 200)]
        public string FileName { get; set; }

        [SugarColumn(Length = 500)]
        public string FilePath { get; set; }

        [SugarColumn(Length = 100)]
        public string ThumbnailPath { get; set; }  // 视频缩略图

        [SugarColumn(Length = 500)]
        public string Description { get; set; }

        public int Duration { get; set; }  // 视频时长(秒)

        [SugarColumn(DefaultValue = "1")]
        public int SortOrder { get; set; } = 1;
    }
}