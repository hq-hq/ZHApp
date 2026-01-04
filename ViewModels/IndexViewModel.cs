using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using MaterialDesignThemes.Wpf;
using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using ZHApp.Helpers;
using ZHApp.Messages;
using ZHApp.Models;
using ZHApp.MyCtl;
using ZHApp.Services;

namespace ZHApp.ViewModels
{
    public partial class IndexViewModel : ObservableObject, IDisposable
    {
        private readonly IDeviceService _deviceService;
        private readonly ICameraService _cameraService;
        private readonly UserSession _userSession;

        [ObservableProperty]
        private ObservableCollection<DeviceItem> _deviceList = new ObservableCollection<DeviceItem>();

        [ObservableProperty]
        private PagedResult<DeviceItem> _pagedResult;

        [ObservableProperty]
        private int _currentPage = 1;

        [ObservableProperty]
        private int _totalPages = 1;

        [ObservableProperty]
        private int _pageSize = 20;

        [ObservableProperty]
        private string _searchText;

        [ObservableProperty]
        private bool _showAlarmedOnly = false;

        [ObservableProperty]
        private int _onlineCount;

        [ObservableProperty]
        private int _totalCount;

        [ObservableProperty]
        private int _offlineCount;

        [ObservableProperty]
        private int _alarmCount;

        [ObservableProperty]
        private bool _isLoading;

        [ObservableProperty]
        private string _lastUpdateTime;

        public IndexViewModel(IDeviceService deviceService, ICameraService cameraService, UserSession userSession)
        {
            _deviceService = deviceService;
            _cameraService = cameraService;
            _userSession = userSession;

            // 订阅设备状态变更
            _deviceService.DeviceStatusChanged += OnDeviceStatusChanged;
            _deviceService.DeviceDataUpdated += OnDeviceDataUpdated;

            // 初始化
            _ = InitializeAsync();
        }

        private async Task InitializeAsync()
        {
            IsLoading = true;
            try
            {
                // 1. 初始化设备服务（会从数据库加载设备列表）
                await _deviceService.InitializeDevicesAsync();

                // 2. 开始监控设备状态
                await _deviceService.StartMonitoringAsync();

                // 3. 加载设备列表
                await LoadDeviceListPagedAsync();

                // 4. 更新统计信息
                UpdateStatistics();

                LastUpdateTime = DateTime.Now.ToString("HH:mm:ss");
            }
            catch (Exception ex)
            {
                _userSession.ShowMessage($"初始化失败: {ex.Message}");
            }
            finally
            {
                IsLoading = false;
            }
        }

        private async Task LoadDeviceListPagedAsync(bool refreshFromDatabase = false)
        {
            try
            {
                IsLoading = true;

                // 如果需要强制从数据库刷新（例如点击刷新按钮）
                if (refreshFromDatabase)
                {
                    Console.WriteLine("=== 强制从数据库刷新设备状态 ===");
                    await RefreshDeviceStatusFromDatabase();
                }

                var request = new PageRequest
                {
                    PageIndex = CurrentPage,
                    PageSize = PageSize,
                    SearchText = SearchText,
                    StatusFilter = "online", // 只显示在线设备
                    HasAlarm = ShowAlarmedOnly ? true : (bool?)null
                };

                PagedResult = await _deviceService.GetDeviceListPagedAsync(request);
                TotalPages = PagedResult.TotalPages;

                App.Current.Dispatcher.Invoke(() =>
                {
                    DeviceList.Clear();
                    foreach (var device in PagedResult.Items)
                    {
                        DeviceList.Add(device);
                    }
                });

                UpdateStatistics();
                Console.WriteLine($"加载完成，在线设备数: {OnlineCount}, 总设备数: {TotalCount}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"加载设备列表失败: {ex.Message}");
                _userSession.ShowMessage($"加载设备列表失败: {ex.Message}");
            }
            finally
            {
                IsLoading = false;
            }
        }

        // 新增方法：从数据库刷新设备状态
        private async Task RefreshDeviceStatusFromDatabase()
        {
            try
            {
                Console.WriteLine("正在从数据库刷新设备状态...");

                // 1. 重新从数据库加载所有设备
                var allDevices = await SqlSugarHelper.Db.Queryable<Devices>().ToListAsync();

                // 2. 清除当前缓存并重新初始化
                await _deviceService.InitializeDevicesAsync();

                Console.WriteLine($"数据库中共有 {allDevices.Count} 台设备");

                // 3. 更新统计信息
                UpdateStatistics();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"刷新设备状态失败: {ex.Message}");
            }
        }

        [RelayCommand]
        async Task Refresh()
        {
            Console.WriteLine("=== 执行刷新命令 ===");

            try
            {
                // 通过 DeviceService 从数据库刷新
                await _deviceService.RefreshFromDatabaseAsync();

                // 重新加载列表
                await LoadDeviceListPagedAsync();

                // 更新统计
                UpdateStatistics();

                LastUpdateTime = DateTime.Now.ToString("HH:mm:ss");

                _userSession.ShowMessage($"刷新完成，当前在线设备: {OnlineCount}台");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"刷新失败: {ex.Message}");
                _userSession.ShowMessage($"刷新失败: {ex.Message}");
            }
        }

        [RelayCommand]
        async Task ShowAllOnline()
        {
            ShowAlarmedOnly = false;
            CurrentPage = 1;
            await LoadDeviceListPagedAsync();
        }

        [RelayCommand]
        async Task ShowAlarmedOnline()
        {
            ShowAlarmedOnly = true;
            CurrentPage = 1;
            await LoadDeviceListPagedAsync();
        }

        [RelayCommand]
        async Task Search()
        {
            CurrentPage = 1;
            await LoadDeviceListPagedAsync();
        }

        [RelayCommand]
        async Task FirstPage()
        {
            if (CurrentPage > 1)
            {
                CurrentPage = 1;
                await LoadDeviceListPagedAsync();
            }
        }

        [RelayCommand]
        async Task PreviousPage()
        {
            if (CurrentPage > 1)
            {
                CurrentPage--;
                await LoadDeviceListPagedAsync();
            }
        }

        [RelayCommand]
        async Task NextPage()
        {
            if (CurrentPage < TotalPages)
            {
                CurrentPage++;
                await LoadDeviceListPagedAsync();
            }
        }

        [RelayCommand]
        async Task LastPage()
        {
            if (CurrentPage < TotalPages)
            {
                CurrentPage = TotalPages;
                await LoadDeviceListPagedAsync();
            }
        }

        [RelayCommand]
        async Task GoToPage(int page)
        {
            if (page >= 1 && page <= TotalPages && page != CurrentPage)
            {
                CurrentPage = page;
                await LoadDeviceListPagedAsync();
            }
        }

        [RelayCommand]
        async Task ViewDevice(DeviceItem device)
        {
            if (device != null)
            {
                Console.WriteLine($"准备跳转到设备详情: {device.DeviceNum}");

                // 首先发送导航消息
                WeakReferenceMessenger.Default.Send("DeviceItemView");

                // 延迟确保页面已加载
                await Task.Delay(200);

                // 然后发送设备编号给详情页
                var message = new DeviceDetailMessage(device.DeviceNum);
                WeakReferenceMessenger.Default.Send(message);
            }
        }

        private void OnDeviceStatusChanged(object sender, DeviceStatusChangedEventArgs e)
        {
            App.Current.Dispatcher.Invoke(() =>
            {
                Console.WriteLine($"设备状态变更: {e.DeviceNum} -> {e.IsOnline}");

                UpdateStatistics();

                var device = DeviceList.FirstOrDefault(d => d.DeviceNum == e.DeviceNum);
                if (device != null)
                {
                    device.DeviceOnline = e.IsOnline ? "在线" : "离线";
                    device.UpdateTime = e.Timestamp;
                }

                LastUpdateTime = DateTime.Now.ToString("HH:mm:ss");
            });
        }

        private void OnDeviceDataUpdated(object sender, DeviceRealTimeData e)
        {
            App.Current.Dispatcher.Invoke(() =>
            {
                var device = DeviceList.FirstOrDefault(d => d.DeviceNum == e.DeviceNum);
                if (device != null)
                {
                    device.HasAlarm = e.HasAlarm;
                    device.AlarmLevel = e.AlarmLevel;
                    device.AlarmMessage = e.AlarmMessage;
                }

                UpdateStatistics();
            });
        }

        // 在 IndexViewModel.cs 中
        private async void UpdateStatistics()
        {
            try
            {
                OnlineCount = _deviceService.OnlineCount;
                TotalCount = _deviceService.TotalCount;
                OfflineCount = _deviceService.OfflineCount;
                AlarmCount = await _deviceService.GetAlarmCountAsync();

                // 获取报警设备信息（现在这个方法在接口中定义了）
                var alarmDevices = await _deviceService.GetAlarmDevicesAsync();

                Console.WriteLine($"统计信息: 在线={OnlineCount}, 总数={TotalCount}, 离线={OfflineCount}, 报警={AlarmCount}");
                Console.WriteLine($"报警设备数: {alarmDevices.Count}");

                // 可以更新界面显示具体的报警设备
                foreach (var alarmDevice in alarmDevices)
                {
                    Console.WriteLine($"设备 {alarmDevice.Key} 报警: {alarmDevice.Value.AlarmMessage}");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"更新统计信息失败: {ex.Message}");
            }
        }

        public void Dispose()
        {
            _deviceService.DeviceStatusChanged -= OnDeviceStatusChanged;
            _deviceService.DeviceDataUpdated -= OnDeviceDataUpdated;
        }
    }
}