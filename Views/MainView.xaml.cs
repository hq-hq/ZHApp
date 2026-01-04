using CommunityToolkit.Mvvm.Messaging;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Reflection;
using System.Windows.Controls;
using ZHApp.ViewModels;
using Menu = ZHApp.Models.Menu;

namespace ZHApp.Views
{
    public partial class MainView : UserControl
    {
        public MainView()
        {
            InitializeComponent();
            InitData();
            InitRegisterMessage();
        }

        private void InitRegisterMessage()
        {
            // 设置默认首页
            Page.Content = App.Current.Services.GetService<IndexView>();
            Console.WriteLine("MainView初始化，设置首页为IndexView");

            // 注册导航消息
            WeakReferenceMessenger.Default.Register<string>(this, (sender, targetViewName) =>
            {
                Console.WriteLine($"MainView 收到字符串导航消息: {targetViewName}");
                NavigateToView(targetViewName);
            });

            // 注册 Menu 类型的导航
            WeakReferenceMessenger.Default.Register<Menu>(this, (sender, arg) =>
            {
                Console.WriteLine($"MainView 收到菜单导航消息: {arg.View}");
                NavigateToView(arg.View);
            });
        }

        private void NavigateToView(string viewName)
        {
            Console.WriteLine($"=== MainView.NavigateToView 开始 ===");
            Console.WriteLine($"目标视图: {viewName}");
            // 先清理当前页面的资源
            if (Page.Content is IDisposable disposable)
            {
                disposable.Dispose();
            }
            try
            {
                switch (viewName)
                {
                    case "IndexView":
                        var indexView = App.Current.Services.GetService<IndexView>();
                        // 清除可能的 DataContext 继承
                        indexView.DataContext = App.Current.Services.GetService<IndexViewModel>();
                        Page.Content = indexView;
                        Console.WriteLine("导航到 IndexView");
                        break;

                    case "DeviceItemView":
                        // 重要：获取瞬时的 DeviceItemView
                        var deviceView = App.Current.Services.GetService<DeviceItemView>();
                        if (deviceView != null)
                        {
                            // 关键：确保 DataContext 不被继承，设置自己的 ViewModel
                            deviceView.DataContext = App.Current.Services.GetService<DeviceItemViewModel>();
                            Page.Content = deviceView;
                            Console.WriteLine("导航到 DeviceItemView");
                        }
                        else
                        {
                            Console.WriteLine("无法获取 DeviceItemView 实例");
                            Page.Content = App.Current.Services.GetService<IndexView>();
                        }
                        break;

                    case "MaintenanceGuideView":
                        var guideView = App.Current.Services.GetService<MaintenanceGuideView>();
                        // 关键：创建新的 ViewModel 实例
                        var guideViewModel = App.Current.Services.GetService<MaintenanceGuideViewModel>();

                        // 确保 DataContext 正确
                        guideView.DataContext = guideViewModel;
                        Page.Content = guideView;
                        Console.WriteLine("导航到 MaintenanceGuideView");
                        break;
                    case "UserView":
                        var userView = App.Current.Services.GetService<UserView>();
                        // 清除可能的 DataContext 继承
                        userView.DataContext = App.Current.Services.GetService<UserViewModel>();
                        Page.Content = userView;
                        Console.WriteLine("导航到 userView");
                        break;
                    case "LogView":
                        var logView = App.Current.Services.GetService<LogView>();
                        // 清除可能的 DataContext 继承
                        logView.DataContext = App.Current.Services.GetService<LogViewModel>();
                        Page.Content = logView;
                        Console.WriteLine("导航到 logView");
                        break;
                    default:
                        // 对于其他视图...
                        break;
                }
            }
            catch (Exception ex)
            {
                Page.Content = App.Current.Services.GetService<IndexView>();
                Console.WriteLine($"导航失败: {ex.Message}");
            }

            Console.WriteLine($"=== MainView.NavigateToView 结束 ===");
        }

        private void InitData()
        {
            DataContext = App.Current.Services.GetService<MainViewModel>();
        }
    }
}