using CommunityToolkit.Mvvm.Messaging;
using Microsoft.Extensions.DependencyInjection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using ZHApp.Messages;
using ZHApp.Models;
using ZHApp.ViewModels;

namespace ZHApp.Views
{
    public partial class MaintenanceGuideView : UserControl
    {
        public MaintenanceGuideView()
        {
            InitializeComponent();

            // 设置 DataContext
            DataContext = App.Current.Services.GetService<MaintenanceGuideViewModel>();

            // 订阅消息
            WeakReferenceMessenger.Default.Register<MaintenanceGuideMessage>(this, OnMaintenanceGuideMessageReceived);
        }

        private void OnMaintenanceGuideMessageReceived(object recipient, MaintenanceGuideMessage message)
        {
            if (message != null && !string.IsNullOrEmpty(message.DeviceNum))
            {
                if (DataContext is MaintenanceGuideViewModel viewModel)
                {
                    viewModel.Initialize(message.DeviceNum);
                }
            }
        }

        // 添加故障代码项点击事件处理器
        private void FaultCodeItem_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (sender is ListViewItem item && item.DataContext is FaultCode faultCode)
            {
                if (DataContext is MaintenanceGuideViewModel viewModel)
                {
                    // 直接调用 ViewModel 方法
                    viewModel.SelectFaultCodeCommand.Execute(faultCode);
                    e.Handled = true;
                }
            }
        }
    }
}