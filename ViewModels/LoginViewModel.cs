using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using Npgsql.Replication.PgOutput.Messages;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using ZHApp.Helpers;
using ZHApp.Messages;
using ZHApp.Models;
using ZHApp.Services;

namespace ZHApp.ViewModels
{
    public partial class LoginViewModel: ObservableObject
    {
        public UserSession UserSessionProp { get; }
        public LoginViewModel(UserSession userSessionProp)
        {
            UserSessionProp = userSessionProp;
        }

        [ObservableProperty]
        string _userName="oper"; 

        [ObservableProperty]
        string _userPass="oper";

        [RelayCommand]
        void Login()
        {
            if (string.IsNullOrEmpty(UserName) || string.IsNullOrEmpty(UserPass))
            {
                MessageBox.Show("用户名或密码为空");

                return;
            }

            // 如果不为空，查询是否在数据库中，如果不在数据库中则弹窗提醒
            var userList = SqlSugarHelper.Db.Queryable<User>().Where(x => x.UserName == UserName
            && x.Password == UserPass).ToList();

            if (userList.Count > 0)
            {
                UserSessionProp.CurrentUser = userList[0];
                WeakReferenceMessenger.Default.Send(new LoginMessage(userList[0]));
            }
            else
            {
                MessageBox.Show("用户名或密码错误！");
            }
        }
    }
}
