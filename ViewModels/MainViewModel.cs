using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using ZHApp.Helpers;
using ZHApp.Messages;
using ZHApp.Models;
using ZHApp.Services;

namespace ZHApp.ViewModels
{
    public partial class MainViewModel: ObservableObject
    
    {
        public UserSession UserSessionProp { get; }
        public List<Menu> MenuEntities { get; set; } = new();
        public MainViewModel(UserSession userSessionProp)
        {
            UserSessionProp = userSessionProp;
            InitData();
        }

        private void InitData()
        {
            MenuEntities = SqlSugarHelper.Db.Queryable<Menu>().ToList();
        }

        /// <summary>
        /// 按钮被点击需要导航到固定的页面
        /// </summary>
        /// <param name="menu"></param>
        [RelayCommand]
        void Navigation(Menu menu)
        {
            WeakReferenceMessenger.Default.Send(menu);
        }


        [RelayCommand]
        void ChangeUser()
        {
            WeakReferenceMessenger.Default.Send(new LogoutMessage(UserSessionProp.CurrentUser));
        }
    }
}
