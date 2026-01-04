using CommunityToolkit.Mvvm.ComponentModel;
using MaterialDesignThemes.Wpf;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using ZHApp.Models;
using ZHApp.MyCtl;

namespace ZHApp.Services
{
    public class UserSession : ObservableObject
    {
        private User _user = new User() { UserName = "oper", Password = "oper" };

        public User CurrentUser
        {
            get => _user;
            set => SetProperty(ref _user, value);
        }

        public void ShowMessage(string content, MessageBoxButton button = MessageBoxButton.OK)
        {
            App.Current.Dispatcher.Invoke(() =>
            {
                DialogHost.Show(new Dialog(content, button), "ShellDialog");
            });
        }

    }
}
