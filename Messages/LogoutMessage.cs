using CommunityToolkit.Mvvm.Messaging.Messages;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using ZHApp.Models;

namespace ZHApp.Messages
{
    public class LogoutMessage : ValueChangedMessage<User>
    {
        public LogoutMessage(User value) : base(value)
        {
        }
    }
}
