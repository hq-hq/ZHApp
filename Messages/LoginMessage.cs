using CommunityToolkit.Mvvm.Messaging.Messages;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using ZHApp.Models;

namespace ZHApp.Messages
{
    public class LoginMessage : ValueChangedMessage<User>
    {
        public LoginMessage(User value) : base(value)
        {
        }
    }
}
