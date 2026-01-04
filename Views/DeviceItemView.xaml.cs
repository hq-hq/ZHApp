using CommunityToolkit.Mvvm.Messaging;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Windows;
using System.Windows.Controls;
using ZHApp.Messages;
using ZHApp.ViewModels;

namespace ZHApp.Views
{
    public partial class DeviceItemView : UserControl
    {
        // 添加一个依赖属性来存储 ViewModel
        public static readonly DependencyProperty DeviceItemViewModelProperty =
            DependencyProperty.Register(
                "DeviceItemViewModel",
                typeof(DeviceItemViewModel),
                typeof(DeviceItemView),
                new PropertyMetadata(null, OnDeviceItemViewModelChanged));

        public DeviceItemViewModel DeviceItemViewModel
        {
            get => (DeviceItemViewModel)GetValue(DeviceItemViewModelProperty);
            set => SetValue(DeviceItemViewModelProperty, value);
        }

        public DeviceItemView()
        {
            Console.WriteLine("=== DeviceItemView 构造函数 ===");
            InitializeComponent();

            // 从 DI 容器获取 ViewModel
            this.Loaded += OnLoaded;
            // 监听页面加载和卸载
      
            this.Unloaded += OnUnloaded;
        }

        private void OnLoaded(object sender, RoutedEventArgs e)
        {
            // 页面加载时，获取或创建 ViewModel
            if (DeviceItemViewModel == null)
            {
                DeviceItemViewModel = App.Current.Services.GetService<DeviceItemViewModel>();
                DataContext = DeviceItemViewModel;
            }
        }

        private void OnUnloaded(object sender, RoutedEventArgs e)
        {
            // 页面卸载时，停止所有后台任务
            if (DeviceItemViewModel != null)
            {
                DeviceItemViewModel.Dispose();
            }
        }

        private static void OnDeviceItemViewModelChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var control = d as DeviceItemView;
            if (control != null && e.NewValue is DeviceItemViewModel viewModel)
            {
                control.DataContext = viewModel;
                Console.WriteLine("DeviceItemViewModel 变更，更新 DataContext");
            }
        }

        private async void OnDeviceDetailMessageReceived(object recipient, DeviceDetailMessage message)
        {
            Console.WriteLine($"=== DeviceItemView 收到设备详情消息 ===");
            Console.WriteLine($"消息内容: {message?.Value}");

            if (message != null && !string.IsNullOrEmpty(message.Value))
            {
                if (DataContext is DeviceItemViewModel viewModel)
                {
                    Console.WriteLine($"开始初始化 ViewModel");
                    await viewModel.Initialize(message.Value);
                    Console.WriteLine($"ViewModel 初始化完成");
                }
                else
                {
                    Console.WriteLine($"DataContext 不是 DeviceItemViewModel");
                    Console.WriteLine($"当前 DataContext 类型: {DataContext?.GetType()?.Name}");

                    // 尝试重新设置 DataContext
                    var newViewModel = App.Current.Services.GetService<DeviceItemViewModel>();
                    if (newViewModel != null)
                    {
                        DataContext = newViewModel;
                        DeviceItemViewModel = newViewModel;
                        await newViewModel.Initialize(message.Value);
                    }
                }
            }
            else
            {
                Console.WriteLine("收到空消息");
            }
        }
    }
}