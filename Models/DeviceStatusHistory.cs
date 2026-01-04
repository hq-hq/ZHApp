using SqlSugar;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ZHApp.Models
{
    // 新增：设备状态历史表
    [SugarTable("DeviceStatusHistory")]
    public class DeviceStatusHistory : EntityBase
    {
        [SugarColumn(IsNullable = false)]
        public string DeviceNum { get; set; }

        public int Status { get; set; } // 0:离线, 1:在线
        public string StatusMessage { get; set; }

        [SugarColumn(IsNullable = false)]
        public DateTime ChangeTime { get; set; }
    }
}
