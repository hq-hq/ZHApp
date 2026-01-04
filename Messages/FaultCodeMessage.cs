using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ZHApp.Messages
{
    // 新增：故障代码消息
    public class FaultCodeMessage
    {
        public string FaultCode { get; set; }
        public string DeviceNum { get; set; }  // 可选
        public string EquipmentType { get; set; }  // 可选
    }
}
