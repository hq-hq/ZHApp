using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using System;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using ZHApp.Helpers;
using ZHApp.Messages;
using ZHApp.Models;
using ZHApp.Services;

namespace ZHApp.ViewModels
{
    public partial class DeviceItemViewModel : ObservableObject, IDisposable
    {
        private readonly IDeviceService _deviceService;
        private readonly ICameraService _cameraService;
        private readonly DispatcherTimer _dataRefreshTimer;
        private readonly DispatcherTimer _cameraRefreshTimer;
        private bool _isActive = false;

        [ObservableProperty]
        private string _deviceNum;

        [ObservableProperty]
        private string _deviceName = "加载中...";

        [ObservableProperty]
        private DeviceRealTimeData _realTimeData;

        [ObservableProperty]
        private BitmapImage _cameraImage;

        [ObservableProperty]
        private bool _isCameraConnected;

        [ObservableProperty]
        private bool _isLoading;

        [ObservableProperty]
        private string _errorMessage;

        // 添加一个属性来跟踪是否已初始化
        [ObservableProperty]
        private bool _isInitialized = false;

        public DeviceItemViewModel(IDeviceService deviceService, ICameraService cameraService)
        {
            Console.WriteLine("=== DeviceItemViewModel 构造函数 ===");
            _deviceService = deviceService;
            _cameraService = cameraService;

            // 订阅设备选择消息 - 使用弱引用
            WeakReferenceMessenger.Default.Register<DeviceDetailMessage>(this, OnDeviceDetailMessageReceived);

            // 订阅设备数据更新
            _deviceService.DeviceDataUpdated += OnDeviceDataUpdated;

            // 订阅摄像头帧更新
            _cameraService.FrameReceived += OnCameraFrameReceived;

            // 设置定时器
            _dataRefreshTimer = new DispatcherTimer
            {
                Interval = TimeSpan.FromSeconds(2)
            };
            _dataRefreshTimer.Tick += async (s, e) =>
            {
                if (_isActive) await RefreshDataAsync();
            };

            _cameraRefreshTimer = new DispatcherTimer
            {
                Interval = TimeSpan.FromMilliseconds(100)
            };
            _cameraRefreshTimer.Tick += async (s, e) => await RefreshCameraImageAsync();

            // 初始化默认数据
            RealTimeData = new DeviceRealTimeData
            {
                DeviceNum = "未选择设备",
                Status = "离线"
            };
        }

        private async void OnDeviceDetailMessageReceived(object recipient, DeviceDetailMessage message)
        {
            Console.WriteLine($"=== DeviceItemViewModel 收到设备消息 ===");
            Console.WriteLine($"消息内容: {message?.Value}");

            if (message != null && !string.IsNullOrEmpty(message.Value))
            {
                try
                {
                    DeviceNum = message.Value;
                    Console.WriteLine($"设置 DeviceNum: {DeviceNum}");

                    // 触发属性变更
                    OnPropertyChanged(nameof(DeviceNum));

                    await Initialize(message.Value);
                    IsInitialized = true;
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"处理设备消息失败: {ex.Message}");
                    ErrorMessage = $"处理设备消息失败: {ex.Message}";
                }
            }
            else
            {
                Console.WriteLine("收到空设备消息");
                ErrorMessage = "未收到有效的设备编号";
            }
        }

        public async Task Initialize(string deviceNum)
        {
            Console.WriteLine($"=== Initialize 开始 ===");
            Console.WriteLine($"设备编号: {deviceNum}");

            if (string.IsNullOrEmpty(deviceNum))
            {
                Console.WriteLine("设备编号为空");
                return;
            }

            DeviceNum = deviceNum;
            IsLoading = true;
            ErrorMessage = null;

            try
            {
                // 1. 停止之前的定时器
                _dataRefreshTimer.Stop();
                _cameraRefreshTimer.Stop();

                // 2. 加载设备信息
                await LoadDeviceInfoAsync();
                Console.WriteLine($"设备名称: {DeviceName}");

                // 3. 连接摄像头
                IsCameraConnected = await _cameraService.ConnectAsync(DeviceNum);
                Console.WriteLine($"摄像头连接状态: {IsCameraConnected}");

                // 4. 获取设备实时数据
                RealTimeData = await _deviceService.GetDeviceDataAsync(DeviceNum);
                if (RealTimeData == null)
                {
                    RealTimeData = new DeviceRealTimeData
                    {
                        DeviceNum = DeviceNum,
                        Status = "未知"
                    };
                    Console.WriteLine("创建新的实时数据实例");
                }
                else
                {
                    Console.WriteLine($"获取到实时数据: {RealTimeData.Status}");
                }

                // 5. 订阅设备数据
                await _deviceService.SubscribeDeviceDataAsync(DeviceNum);
                Console.WriteLine("已订阅设备数据");

                // 6. 启动定时器
                _dataRefreshTimer.Start();
                if (IsCameraConnected)
                {
                    _cameraRefreshTimer.Start();
                    Console.WriteLine("启动摄像头刷新定时器");
                }

                Console.WriteLine($"=== Initialize 完成 ===");
            }
            catch (Exception ex)
            {
                ErrorMessage = $"初始化失败: {ex.Message}";
                Console.WriteLine($"初始化异常: {ex.Message}");
                Console.WriteLine($"堆栈: {ex.StackTrace}");
            }
            finally
            {
                IsLoading = false;
            }
        }

        private async Task LoadDeviceInfoAsync()
        {
            try
            {
                Console.WriteLine($"正在加载设备信息: {DeviceNum}");
                var device = await SqlSugarHelper.Db.Queryable<Devices>()
                    .Where(d => d.DeviceNum == DeviceNum)
                    .FirstAsync();

                if (device != null)
                {
                    DeviceName = device.DeviceName ?? "未命名设备";
                    Console.WriteLine($"加载设备信息成功: {DeviceName}");
                }
                else
                {
                    DeviceName = "未知设备";
                    Console.WriteLine($"未找到设备: {DeviceNum}");
                }
            }
            catch (Exception ex)
            {
                DeviceName = "加载失败";
                Console.WriteLine($"加载设备信息失败: {ex.Message}");
            }
        }

        private async Task RefreshDataAsync()
        {
            if (string.IsNullOrEmpty(DeviceNum) || !IsInitialized) return;

            try
            {
                var data = await _deviceService.GetDeviceDataAsync(DeviceNum);
                if (data != null)
                {
                    RealTimeData = data;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"刷新数据失败: {ex.Message}");
            }
        }

        private async Task RefreshCameraImageAsync()
        {
            if (!IsCameraConnected || string.IsNullOrEmpty(DeviceNum) || !IsInitialized) return;

            try
            {
                var snapshot = await _cameraService.GetSnapshotAsync(DeviceNum);
                if (snapshot != null)
                {
                    CameraImage = snapshot;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"刷新摄像头图像失败: {ex.Message}");
            }
        }

        [RelayCommand]
        void ViewMaintenanceGuide()
        {
            Console.WriteLine("=== ViewMaintenanceGuide 命令执行 ===");
            Console.WriteLine($"当前设备编号: {DeviceNum}");
            Console.WriteLine($"当前设备报警代码: {RealTimeData?.AlarmCode}");

            if (!string.IsNullOrEmpty(DeviceNum))
            {
                try
                {
                    // 1. 发送导航消息
                    Console.WriteLine("发送导航消息到 MaintenanceGuideView");
                    WeakReferenceMessenger.Default.Send("MaintenanceGuideView");

                    // 2. 延迟确保页面切换完成
                    Task.Delay(300).Wait(); // 短暂延迟

                    // 3. 发送设备信息和故障代码
                    var message = new MaintenanceGuideMessage
                    {
                        DeviceNum = DeviceNum,
                        FaultCode = RealTimeData?.AlarmCode ?? "" // 传递故障代码
                    };

                    Console.WriteLine($"发送 MaintenanceGuideMessage: 设备={message.DeviceNum}, 故障代码={message.FaultCode}");
                    WeakReferenceMessenger.Default.Send(message);

                    // 4. 同时发送故障代码消息
                    if (!string.IsNullOrEmpty(RealTimeData?.AlarmCode))
                    {
                        var faultCodeMessage = new FaultCodeMessage
                        {
                            FaultCode = RealTimeData.AlarmCode,
                            DeviceNum = DeviceNum
                        };
                        Console.WriteLine($"发送 FaultCodeMessage: {RealTimeData.AlarmCode}");
                        WeakReferenceMessenger.Default.Send(faultCodeMessage);
                    }

                    Console.WriteLine("导航完成");
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"导航失败: {ex.Message}");
                    MessageBox.Show($"导航到维护指导页面失败: {ex.Message}", "错误",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
            else
            {
                MessageBox.Show("请先选择设备", "提示",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        [RelayCommand]
        void Return()
        {
            Console.WriteLine("=== Return 命令执行 ===");

            try
            {
                Console.WriteLine("发送导航消息回 IndexView");
                WeakReferenceMessenger.Default.Send("IndexView");
                Console.WriteLine("导航完成");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"返回失败: {ex.Message}");
                MessageBox.Show($"返回失败: {ex.Message}", "错误",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        [RelayCommand]
        void ViewAlarmDetail()
        {
            if (RealTimeData?.HasAlarm == true)
            {
                Console.WriteLine("查看报警详情");
                MessageBox.Show(RealTimeData.AlarmMessage, "报警详情",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void OnDeviceDataUpdated(object sender, DeviceRealTimeData data)
        {
            if (data.DeviceNum == DeviceNum)
            {
                App.Current.Dispatcher.Invoke(() =>
                {
                    RealTimeData = data;
                });
            }
        }

        private void OnCameraFrameReceived(object sender, CameraFrameEventArgs e)
        {
            if (e.DeviceNum == DeviceNum)
            {
                App.Current.Dispatcher.Invoke(() =>
                {
                    CameraImage = e.Frame;
                });
            }
        }

        public void Activate()
        {
            _isActive = true;
            _dataRefreshTimer.Start();
        }

        public void Deactivate()
        {
            _isActive = false;
            _dataRefreshTimer.Stop();
        }

        public void Dispose()
        {
            Console.WriteLine("=== DeviceItemViewModel Dispose ===");

            _dataRefreshTimer.Stop();
            _cameraRefreshTimer.Stop();

            if (!string.IsNullOrEmpty(DeviceNum))
            {
                try
                {
                    _deviceService.UnsubscribeDeviceDataAsync(DeviceNum).Wait(5000);
                    _cameraService.DisconnectAsync(DeviceNum).Wait(5000);
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"释放资源时出错: {ex.Message}");
                }
            }

            _deviceService.DeviceDataUpdated -= OnDeviceDataUpdated;
            _cameraService.FrameReceived -= OnCameraFrameReceived;
            WeakReferenceMessenger.Default.Unregister<DeviceDetailMessage>(this);
        }
    }
}