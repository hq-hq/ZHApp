using CommunityToolkit.Mvvm.Messaging;
using MahApps.Metro.Controls;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Npgsql.Replication.PgOutput.Messages;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using ZHApp.Messages;
using ZHApp.Services;
using ZHApp.ViewModels;

namespace ZHApp.Views
{
    /// <summary>
    /// ShellView.xaml 的交互逻辑
    /// </summary>
    public partial class ShellView : MetroWindow
    {
        private UserSession _userSession;
        public ShellView(UserSession userSession)
        {
            _userSession = userSession;
            InitializeComponent();
            InitData();
            InitChangeLoginAndWindowView();
        }

        private void InitData()
        {
            // 从 DI 容器获取 ShellViewModel
            DataContext = App.Current.Services.GetService<ShellViewModel>();
        }

        private void InitChangeLoginAndWindowView()
        {
            // 获取登录界面
            container.Content = App.Current.Services.GetService<LoginView>();

            // 如果登录成功，则跳转到主界面上
            WeakReferenceMessenger.Default.Register<LoginMessage>(this, (sender, arg) =>
            {
                container.Content = App.Current.Services.GetService<MainView>();
                Width = 1200;
                Height = 800;
                SetWindowLocation();
            });

            // 切换用户
            WeakReferenceMessenger.Default.Register<LogoutMessage>(this, (sender, arg) =>
            {
                _userSession.CurrentUser = new Models.User()
                {
                    UserName = "oper",
                    Password = "oper"
                };

                container.Content = App.Current.Services.GetService<LoginView>();
                Width = 400;
                Height = 350;
                SetWindowLocation();
            });
        }

        private void SetWindowLocation()
        {
            Left = (SystemParameters.WorkArea.Width - Width) / 3;
            Top = (SystemParameters.WorkArea.Height - Height) / 3;
        }
    }
}
