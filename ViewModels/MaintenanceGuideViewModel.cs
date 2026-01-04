using AngleSharp.Css.Dom;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using SqlSugar;
using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using ZHApp.Helpers;
using ZHApp.Messages;
using ZHApp.Models;

namespace ZHApp.ViewModels
{
    public partial class MaintenanceGuideViewModel : ObservableObject, IDisposable
    {
        private readonly SqlSugarScope _db;
        [ObservableProperty]
        private string _deviceNum;  // 添加这个属性

   

        [ObservableProperty]
        private string _deviceName;

        [ObservableProperty]
        private string _currentFaultCode;  // 新增：当前故障代码

        [ObservableProperty]
        private ObservableCollection<FaultCode> _faultCodeList = new ObservableCollection<FaultCode>();  // 新增：故障代码列表

        [ObservableProperty]
        private FaultCode _selectedFaultCode;  // 新增：选中的故障代码

        [ObservableProperty]
        private ObservableCollection<RemoteGuidance> _guidanceList = new ObservableCollection<RemoteGuidance>();

        [ObservableProperty]
        private ObservableCollection<RemoteGuidance> _filteredGuidanceList = new ObservableCollection<RemoteGuidance>();

        [ObservableProperty]
        private string _currentCategory = "全部";

        [ObservableProperty]
        private RemoteGuidance _selectedGuidance;

        [ObservableProperty]
        private ObservableCollection<GuidanceStep> _steps = new ObservableCollection<GuidanceStep>();

        [ObservableProperty]
        private GuidanceStep _currentStep;

        [ObservableProperty]
        private int _currentStepNumber = 1;

        [ObservableProperty]
        private int _totalSteps = 0;

        [ObservableProperty]
        private bool _hasPreviousStep = false;

        [ObservableProperty]
        private bool _hasNextStep = false;

        [ObservableProperty]
        private string _progressText = "步骤 0/0";

        [ObservableProperty]
        private bool _isLoading = false;

        [ObservableProperty]
        private bool _showFaultCodePanel = false;  // 新增：是否显示故障代码面板

        [ObservableProperty]
        private bool _hasGuidance = true;

        // 添加属性来判断是否有故障代码
        [ObservableProperty]
        private bool _hasFaultCodes = true;

        [ObservableProperty]
        private string _deviceDisplayInfo = "请选择设备";


        [ObservableProperty]
        private ObservableCollection<GuidanceMedia> _mediaList = new ObservableCollection<GuidanceMedia>();

        [ObservableProperty]
        private GuidanceMedia _selectedMedia;

        [ObservableProperty]
        private bool _hasMedia;

        [ObservableProperty]
        private string _currentVideoPath;


        // 在 MaintenanceGuideViewModel 中添加
        private bool _showDefaultPrompt = true;
        public bool ShowDefaultPrompt
        {
            get => _showDefaultPrompt;
            set => SetProperty(ref _showDefaultPrompt, value);
        }

        // 添加防循环保护字段
        private bool _isUpdating = false;

        // 修改 OnPropertyChanged 方法来更新 ShowDefaultPrompt
        protected override void OnPropertyChanged(PropertyChangedEventArgs e)
        {
            // 防止无限循环
            if (_isUpdating)
            {
                Console.WriteLine($"=== 防止循环：跳过 {e.PropertyName} ===");
                return;
            }

            try
            {
                _isUpdating = true;

                // 先调用基类方法
                base.OnPropertyChanged(e);

                Console.WriteLine($"=== 属性变更: {e.PropertyName} ===");

                // 处理特定的属性变更逻辑
                switch (e.PropertyName)
                {
                    case nameof(SelectedFaultCode):
                        Console.WriteLine($"SelectedFaultCode 变更: {SelectedFaultCode?.Code ?? "null"}");
                        UpdateShowDefaultPrompt();
                        break;

                    case nameof(SelectedGuidance):
                        Console.WriteLine($"SelectedGuidance 变更: {SelectedGuidance?.Title ?? "null"}");
                        UpdateShowDefaultPrompt();
                        break;

                    case nameof(CurrentStepNumber):
                        Console.WriteLine($"CurrentStepNumber 变更: {CurrentStepNumber}");
                        UpdateStepNavigation(); // 确保步骤导航更新
                        break;
                }
            }
            finally
            {
                _isUpdating = false;
            }
        }

        // 提取更新 ShowDefaultPrompt 的方法
        private void UpdateShowDefaultPrompt()
        {
            bool newValue = SelectedFaultCode == null && SelectedGuidance == null;

            if (_showDefaultPrompt != newValue)
            {
                _showDefaultPrompt = newValue;
                Console.WriteLine($"ShowDefaultPrompt 更新为: {_showDefaultPrompt}");

                // 手动触发属性变更，但确保不会循环
                OnPropertyChanged(nameof(ShowDefaultPrompt));
            }
        }

        public MaintenanceGuideViewModel()
        {
            _db = SqlSugarHelper.Db;

            Console.WriteLine("MaintenanceGuideViewModel 初始化");

            // 订阅消息 - 使用强引用确保不丢失消息
            WeakReferenceMessenger.Default.Register<MaintenanceGuideMessage>(this, OnDeviceSelected);
            WeakReferenceMessenger.Default.Register<FaultCodeMessage>(this, OnFaultCodeMessageReceived);

            // 订阅导航消息
            WeakReferenceMessenger.Default.Register<string>(this, (recipient, viewName) =>
            {
                if (viewName == "MaintenanceGuideView")
                {
                    Console.WriteLine("MaintenanceGuideViewModel 收到导航消息");
                }
            });
        }

        // 新增：处理故障代码消息
        private void OnFaultCodeMessageReceived(object recipient, FaultCodeMessage message)
        {
            Console.WriteLine($"=== OnFaultCodeMessageReceived 被调用 ===");
            Console.WriteLine($"收到故障代码消息: {message?.FaultCode}, 设备={message?.DeviceNum}");

            if (message != null && !string.IsNullOrEmpty(message.FaultCode))
            {
                // 设置故障代码
                CurrentFaultCode = message.FaultCode;

                // 如果消息中有设备编号，也设置它
                if (!string.IsNullOrEmpty(message.DeviceNum) && string.IsNullOrEmpty(_deviceNum))
                {
                    _deviceNum = message.DeviceNum;
                }

                ShowFaultCodePanel = true;

                Console.WriteLine($"设置故障代码: {CurrentFaultCode}");

                // 在UI线程执行
                App.Current.Dispatcher.Invoke(async () =>
                {
                    await SearchMaintenanceByFaultCodeAsync(CurrentFaultCode);
                });
            }
        }

        public void Initialize(string deviceNum)
        {
            if (!string.IsNullOrEmpty(deviceNum))
            {
                _deviceNum = deviceNum;
                DeviceNum = deviceNum;  // 设置公共属性
                Console.WriteLine($"MaintenanceGuideViewModel 初始化，设备编号: {deviceNum}");

                LoadDeviceInfoAsync().ConfigureAwait(false);
                LoadGuidanceListAsync().ConfigureAwait(false);
                LoadFaultCodeListAsync().ConfigureAwait(false);
            }
        }

        private void OnDeviceSelected(object recipient, MaintenanceGuideMessage message)
        {
            Console.WriteLine($"=== OnDeviceSelected 被调用 ===");
            Console.WriteLine($"收到消息: 设备={message?.DeviceNum}, 故障代码={message?.FaultCode}");

            if (message != null && !string.IsNullOrEmpty(message.DeviceNum))
            {
                // 在UI线程上执行
                App.Current.Dispatcher.Invoke(() =>
                {
                    DeviceNum = message.DeviceNum;

                    // 设置显示信息（暂时设置为设备编号，后续加载详细名称）
                    DeviceDisplayInfo = $"设备 {DeviceNum}";

                    // 如果有故障代码，设置它
                    if (!string.IsNullOrEmpty(message.FaultCode))
                    {
                        CurrentFaultCode = message.FaultCode;
                        ShowFaultCodePanel = true;
                        Console.WriteLine($"设置故障代码: {CurrentFaultCode}");
                    }

                    Console.WriteLine($"设置设备编号: {DeviceNum}");

                    // 异步加载数据
                    LoadDeviceInfoAsync().ConfigureAwait(false);
                    LoadGuidanceListAsync().ConfigureAwait(false);
                    LoadFaultCodeListAsync().ConfigureAwait(false);
                });
            }
            else
            {
                Console.WriteLine("收到空消息或空设备编号");
            }
        }

        private async Task LoadFaultCodeListAsync()
        {
            IsLoading = true;
            try
            {
                var faultCodes = await _db.Queryable<FaultCode>()
                    .Where(f => f.Status == "启用")
                    .OrderBy(f => f.Code)
                    .ToListAsync();

                App.Current.Dispatcher.Invoke(() =>
                {
                    FaultCodeList.Clear();
                    foreach (var faultCode in faultCodes)
                    {
                        FaultCodeList.Add(faultCode);
                    }

                    // 更新是否有故障代码
                    HasFaultCodes = FaultCodeList.Count > 0;
                });
            }
            catch (Exception ex)
            {
                Console.WriteLine($"加载故障代码列表失败: {ex.Message}");
                HasFaultCodes = false;
            }
            finally
            {
                IsLoading = false;
            }
        }

        // Fix for CS0119 and CS0103 errors

        // The issue with CS0119 is that `SelectGuidance` is a method, and you cannot use `Execute` on it directly.
        // The issue with CS0103 is that the variable `guidance` is not defined in the context where it is being used.

        private async Task SearchMaintenanceByFaultCodeAsync(string faultCode)
        {
            IsLoading = true;
            try
            {
                Console.WriteLine($"=== SearchMaintenanceByFaultCodeAsync 开始 ===");
                Console.WriteLine($"搜索故障代码: {faultCode}");

                // 1. 查找故障代码对应的维护指导
                var faultCodeInfo = await _db.Queryable<FaultCode>()
                    .FirstAsync(f => f.Code == faultCode && f.Status == "启用");

                if (faultCodeInfo != null)
                {
                    Console.WriteLine($"找到故障代码: {faultCodeInfo.Code}");
                    SelectedFaultCode = faultCodeInfo;

                    // 触发属性变更通知
                    OnPropertyChanged(nameof(SelectedFaultCode));

                    // 2. 如果有关联的维护指导，直接加载
                    if (faultCodeInfo.RelatedGuidanceId.HasValue)
                    {
                        Console.WriteLine($"故障代码有关联指导ID: {faultCodeInfo.RelatedGuidanceId}");
                        var guidance = await _db.Queryable<RemoteGuidance>()
                            .FirstAsync(g => g.Id == faultCodeInfo.RelatedGuidanceId.Value && g.Status == "启用");

                        if (guidance != null)
                        {
                            Console.WriteLine($"找到关联指导: {guidance.Title}");
                            SelectedGuidance = guidance;
                            OnPropertyChanged(nameof(SelectedGuidance));

                            // 异步加载步骤和多媒体
                            await LoadGuidanceStepsAsync(guidance.Id);
                            await LoadGuidanceMediaAsync(guidance.Id);
                        }
                        else
                        {
                            Console.WriteLine("关联指导不存在");
                            // 显示故障代码详情，但没有关联指导
                            SelectedGuidance = null;
                            OnPropertyChanged(nameof(SelectedGuidance));
                        }
                    }
                    else
                    {
                        Console.WriteLine("故障代码没有关联指导，进行搜索");
                        // 如果没有直接关联，根据故障名称和描述搜索相关指导
                        await SearchRelatedGuidanceAsync(faultCodeInfo);
                    }
                }
                else
                {
                    Console.WriteLine($"未找到故障代码: {faultCode}");
                    SelectedGuidance = null;
                    OnPropertyChanged(nameof(SelectedGuidance));
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"搜索维护指导失败: {ex.Message}");
                Console.WriteLine($"堆栈跟踪: {ex.StackTrace}");
                SelectedGuidance = null;
                OnPropertyChanged(nameof(SelectedGuidance));
            }
            finally
            {
                IsLoading = false;
                Console.WriteLine($"=== SearchMaintenanceByFaultCodeAsync 结束 ===");
                Console.WriteLine($"SelectedGuidance: {SelectedGuidance?.Title ?? "null"}");
                Console.WriteLine($"SelectedFaultCode: {SelectedFaultCode?.Code ?? "null"}");
            }
        }

        // 新增：搜索相关维护指导
        private async Task SearchRelatedGuidanceAsync(FaultCode faultCode)
        {
            try
            {
                Console.WriteLine($"=== SearchRelatedGuidanceAsync 开始 ===");
                Console.WriteLine($"搜索与故障 {faultCode.Code} 相关的指导");

                // 根据故障名称搜索相关指导
                var relatedGuidances = await _db.Queryable<RemoteGuidance>()
                    .Where(g => g.Status == "启用" &&
                               (g.Title.Contains(faultCode.Name) ||
                                g.Scenario.Contains(faultCode.Name) ||
                                (g.RelatedFaultCodes != null && g.RelatedFaultCodes.Contains(faultCode.Code))))
                    .ToListAsync();

                Console.WriteLine($"找到 {relatedGuidances.Count} 个相关指导");

                App.Current.Dispatcher.Invoke(() =>
                {
                    GuidanceList.Clear();
                    FilteredGuidanceList.Clear();
                    foreach (var guidance in relatedGuidances)
                    {
                        GuidanceList.Add(guidance);
                        FilteredGuidanceList.Add(guidance);
                    }

                    if (GuidanceList.Count == 0)
                    {
                        Console.WriteLine("没有找到相关指导");
                        MessageBox.Show($"未找到与故障代码 {faultCode.Code} 相关的维护指导", "提示",
                            MessageBoxButton.OK, MessageBoxImage.Information);

                        // 清空当前选择
                        SelectedGuidance = null;
                        Steps.Clear();
                        MediaList.Clear();
                        CurrentStepNumber = 1;
                        TotalSteps = 0;
                        UpdateStepNavigation();
                    }
                    else if (GuidanceList.Count == 1)
                    {
                        // 如果只有一个结果，自动选择
                        Console.WriteLine($"自动选择唯一指导: {GuidanceList.First().Title}");
                        SelectedGuidance = GuidanceList.First();
                        LoadGuidanceStepsAsync(SelectedGuidance.Id).ConfigureAwait(false);
                        LoadGuidanceMediaAsync(SelectedGuidance.Id).ConfigureAwait(false);
                    }
                    else
                    {
                        Console.WriteLine("找到多个相关指导，等待用户选择");
                        // 有多个结果，等待用户选择
                        SelectedGuidance = null;
                        Steps.Clear();
                        MediaList.Clear();
                        CurrentStepNumber = 1;
                        TotalSteps = 0;
                        UpdateStepNavigation();
                    }
                });
            }
            catch (Exception ex)
            {
                Console.WriteLine($"搜索相关指导失败: {ex.Message}");
                Console.WriteLine($"堆栈跟踪: {ex.StackTrace}");
            }
            finally
            {
                Console.WriteLine($"=== SearchRelatedGuidanceAsync 结束 ===");
            }
        }

        // 修改 SelectGuidance 方法
        [RelayCommand]
        async Task SelectGuidance(RemoteGuidance guidance)
        {
            if (guidance != null)
            {
                SelectedGuidance = guidance;
                await LoadGuidanceStepsAsync(guidance.Id);
                await LoadGuidanceMediaAsync(guidance.Id); // 新增：加载多媒体
            }
        }


        // 修复 SelectFaultCode 命令
        [RelayCommand]
        async Task SelectFaultCode(FaultCode faultCode)
        {
            if (faultCode != null)
            {
                Console.WriteLine($"=== SelectFaultCode 被调用 ===");
                Console.WriteLine($"选择故障代码: {faultCode.Code}");

                // 先重置显示（但不重置 SelectedGuidance）
                ResetDisplay();

                // 设置新选择的故障代码
                SelectedFaultCode = faultCode;
                CurrentFaultCode = faultCode.Code;
                ShowFaultCodePanel = true;

                Console.WriteLine($"SelectedFaultCode 已设置: {SelectedFaultCode?.Code}");
                Console.WriteLine($"ShowFaultCodePanel 已设置: {ShowFaultCodePanel}");

                // 触发属性变更通知
                OnPropertyChanged(nameof(SelectedFaultCode));
                OnPropertyChanged(nameof(CurrentFaultCode));
                OnPropertyChanged(nameof(ShowFaultCodePanel));

                await SearchMaintenanceByFaultCodeAsync(faultCode.Code);
            }
        }

        // 新增：故障代码搜索命令
        [RelayCommand]
        async Task SearchFaultCode()
        {
            if (!string.IsNullOrEmpty(CurrentFaultCode))
            {
                await SearchMaintenanceByFaultCodeAsync(CurrentFaultCode.Trim());
            }
        }

        // 新增：返回常规维护指导视图
        [RelayCommand]
        void BackToNormalView()
        {
            ShowFaultCodePanel = false;
            CurrentFaultCode = string.Empty;
            SelectedFaultCode = null;
        }

        private async Task LoadDeviceInfoAsync()
        {
            try
            {
                if (!string.IsNullOrEmpty(DeviceNum))
                {
                    var device = await _db.Queryable<Devices>()
                        .Where(d => d.DeviceNum == DeviceNum)
                        .FirstAsync();

                    App.Current.Dispatcher.Invoke(() =>
                    {
                        if (device != null)
                        {
                            DeviceName = device.DeviceName;
                            // 更新显示信息
                            DeviceDisplayInfo = $"{device.DeviceName} ({DeviceNum})";
                        }
                        else
                        {
                            DeviceDisplayInfo = $"设备 {DeviceNum} (未找到)";
                        }
                    });
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"加载设备信息失败: {ex.Message}");
                App.Current.Dispatcher.Invoke(() =>
                {
                    DeviceDisplayInfo = $"设备 {DeviceNum} (加载失败)";
                });
            }
        }

        private async Task LoadGuidanceListAsync()
        {
            IsLoading = true;
            try
            {
                var guidances = await _db.Queryable<RemoteGuidance>()
                    .Where(g => g.DeviceNum == DeviceNum && g.Status == "启用")
                    .OrderBy(g => g.GuidanceType)
                    .ToListAsync();

                App.Current.Dispatcher.Invoke(() =>
                {
                    GuidanceList.Clear();
                    FilteredGuidanceList.Clear();
                    foreach (var guidance in guidances)
                    {
                        GuidanceList.Add(guidance);
                        FilteredGuidanceList.Add(guidance);
                    }

                    // 更新是否有指导数据
                    HasGuidance = GuidanceList.Count > 0;

                    // 自动选择第一个指导（新增代码）
                    if (GuidanceList.Count > 0 && SelectedGuidance == null)
                    {
                        SelectedGuidance = GuidanceList.First();
                        LoadGuidanceStepsAsync(SelectedGuidance.Id).ConfigureAwait(false);
                        LoadGuidanceMediaAsync(SelectedGuidance.Id).ConfigureAwait(false);
                    }
                });
            }
            catch (Exception ex)
            {
                Console.WriteLine($"加载指导列表失败: {ex.Message}");
                HasGuidance = false;
            }
            finally
            {
                IsLoading = false;
            }
        }


        private async Task LoadGuidanceStepsAsync(int guidanceId)
        {
            Console.WriteLine($"=== LoadGuidanceStepsAsync 开始 ===");
            Console.WriteLine($"加载指导ID {guidanceId} 的步骤");

            IsLoading = true;
            try
            {
                var steps = await _db.Queryable<GuidanceStep>()
                    .Where(s => s.GuidanceId == guidanceId)
                    .OrderBy(s => s.StepNumber)
                    .ToListAsync();

                Console.WriteLine($"找到 {steps.Count} 个步骤");

                // 确保在 UI 线程上执行
                await App.Current.Dispatcher.InvokeAsync(() =>
                {
                    Steps.Clear();
                    foreach (var step in steps)
                    {
                        Steps.Add(step);
                    }

                    Console.WriteLine($"Steps 集合现在有 {Steps.Count} 个步骤");

                    if (Steps.Count > 0)
                    {
                        CurrentStepNumber = 1;
                        CurrentStep = Steps.First();
                        TotalSteps = Steps.Count;

                        Console.WriteLine($"设置 TotalSteps = {TotalSteps}");
                        Console.WriteLine($"设置 CurrentStepNumber = {CurrentStepNumber}");

                        // 关键：先更新字段，再触发通知
                        _totalSteps = Steps.Count;
                        _currentStepNumber = 1;
                        _currentStep = Steps.First();

                        // 触发属性变更 - 使用正确的顺序
                        OnPropertyChanged(nameof(CurrentStep));
                        OnPropertyChanged(nameof(CurrentStepNumber));
                        OnPropertyChanged(nameof(TotalSteps));
                        OnPropertyChanged(nameof(Steps));

                        // 强制更新导航状态
                        UpdateStepNavigation();

                        Console.WriteLine($"更新后 TotalSteps = {TotalSteps}");
                        Console.WriteLine($"更新后 ProgressText = {ProgressText}");
                    }
                    else
                    {
                        CurrentStepNumber = 0;
                        CurrentStep = null;
                        TotalSteps = 0;

                        OnPropertyChanged(nameof(CurrentStep));
                        OnPropertyChanged(nameof(CurrentStepNumber));
                        OnPropertyChanged(nameof(TotalSteps));

                        UpdateStepNavigation();
                    }
                });
            }
            catch (Exception ex)
            {
                Console.WriteLine($"加载步骤失败: {ex.Message}");
                Console.WriteLine($"堆栈跟踪: {ex.StackTrace}");
            }
            finally
            {
                IsLoading = false;
                Console.WriteLine($"=== LoadGuidanceStepsAsync 结束 ===");
            }
        }

        [RelayCommand]
        void PreviousStep()
        {
            if (CurrentStepNumber > 1)
            {
                CurrentStepNumber--;
                CurrentStep = Steps[CurrentStepNumber - 1];
                UpdateStepNavigation();
            }
        }

        [RelayCommand]
        void NextStep()
        {
            if (CurrentStepNumber < TotalSteps)
            {
                CurrentStepNumber++;
                CurrentStep = Steps[CurrentStepNumber - 1];
                UpdateStepNavigation();
            }
        }

        [RelayCommand]
        void GoToStep(int stepNumber)
        {
            if (stepNumber >= 1 && stepNumber <= TotalSteps)
            {
                CurrentStepNumber = stepNumber;
                CurrentStep = Steps[stepNumber - 1];
                UpdateStepNavigation();
            }
        }

        [RelayCommand]
        void CompleteGuidance()
        {
            MessageBox.Show("操作指导已完成！", "完成",
                MessageBoxButton.OK, MessageBoxImage.Information);
        }

        // 添加筛选命令
        [RelayCommand]
        void FilterGuidance(string category)
        {
            CurrentCategory = category;

            if (category == "全部")
            {
                FilteredGuidanceList.Clear();
                foreach (var guidance in GuidanceList)
                {
                    FilteredGuidanceList.Add(guidance);
                }
            }
            else
            {
                FilteredGuidanceList.Clear();
                foreach (var guidance in GuidanceList)
                {
                    if (guidance.GuidanceType.Contains(category) || guidance.Title.Contains(category))
                    {
                        FilteredGuidanceList.Add(guidance);
                    }
                }
            }
        }

        private void UpdateStepNavigation()
        {
            try
            {
                Console.WriteLine($"=== UpdateStepNavigation 开始 ===");
                Console.WriteLine($"输入参数: CurrentStepNumber={CurrentStepNumber}, TotalSteps={TotalSteps}");
                Console.WriteLine($"Steps.Count={Steps.Count}");

                // 计算新值
                bool newHasPrevious = CurrentStepNumber > 1;
                bool newHasNext = CurrentStepNumber < TotalSteps && TotalSteps > 0;
                string newProgressText = $"步骤 {CurrentStepNumber}/{TotalSteps}";

                Console.WriteLine($"计算结果: HasPrevious={newHasPrevious}, HasNext={newHasNext}, ProgressText={newProgressText}");

                // 直接更新字段（不检查是否变化，确保总是更新）
                _hasPreviousStep = newHasPrevious;
                _hasNextStep = newHasNext;
                _progressText = newProgressText;

                Console.WriteLine($"字段已更新: HasPreviousStep={_hasPreviousStep}, HasNextStep={_hasNextStep}, ProgressText={_progressText}");

                // 在 UI 线程上触发属性变更
                App.Current.Dispatcher.Invoke(() =>
                {
                    Console.WriteLine("触发属性变更通知...");
                    OnPropertyChanged(nameof(HasPreviousStep));
                    OnPropertyChanged(nameof(HasNextStep));
                    OnPropertyChanged(nameof(ProgressText));

                    // 也触发 Steps 和 TotalSteps 的变更，确保UI更新
                    OnPropertyChanged(nameof(Steps));
                    OnPropertyChanged(nameof(TotalSteps));

                    Console.WriteLine("属性变更通知完成");
                });

                Console.WriteLine($"=== UpdateStepNavigation 结束 ===");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"UpdateStepNavigation 错误: {ex.Message}");
            }
        }


        // 添加方法：根据故障代码分类查找相关指导
        private async Task SearchGuidanceByFaultCodeCategory(string faultCode)
        {
            try
            {
                // 1. 获取故障代码信息
                var faultCodeInfo = await _db.Queryable<FaultCode>()
                    .FirstAsync(f => f.Code == faultCode && f.Status == "启用");

                if (faultCodeInfo != null)
                {
                    // 2. 根据故障分类查找相关指导
                    var category = faultCodeInfo.Category; // "机械", "电气", "液压"

                    var relatedGuidances = await _db.Queryable<RemoteGuidance>()
                        .Where(g => g.Status == "启用" &&
                                   (g.PrimaryCategory == category ||
                                    g.Category.Contains(category) ||
                                    g.Title.Contains(faultCodeInfo.Name)))
                        .OrderByDescending(g => g.HasVideo) // 有视频的优先
                        .ToListAsync();

                    App.Current.Dispatcher.Invoke(() =>
                    {
                        GuidanceList.Clear();
                        FilteredGuidanceList.Clear();
                        foreach (var guidance in relatedGuidances)
                        {
                            GuidanceList.Add(guidance);
                            FilteredGuidanceList.Add(guidance);
                        }

                        if (GuidanceList.Count == 1)
                        {
                            // 自动选择第一个
                            SelectedGuidance = GuidanceList.First();
                            LoadGuidanceStepsAsync(SelectedGuidance.Id).ConfigureAwait(false);
                            LoadGuidanceMediaAsync(SelectedGuidance.Id).ConfigureAwait(false);
                        }
                    });
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"根据故障代码分类查找指导失败: {ex.Message}");
            }
        }

        // 新增方法：加载多媒体资源
        private async Task LoadGuidanceMediaAsync(int guidanceId)
        {
            try
            {
                var mediaList = await _db.Queryable<GuidanceMedia>()
                    .Where(m => m.GuidanceId == guidanceId)
                    .OrderBy(m => m.SortOrder)
                    .ToListAsync();

                Console.WriteLine($"找到 {mediaList.Count} 个多媒体资源");

                App.Current.Dispatcher.Invoke(() =>
                {
                    MediaList.Clear();

                    // 只添加有有效文件路径的多媒体
                    foreach (var media in mediaList)
                    {
                        // 检查文件路径是否有效
                        if (!string.IsNullOrEmpty(media.FilePath) &&
                            File.Exists(GetFullPath(media.FilePath)))
                        {
                            MediaList.Add(media);
                            Console.WriteLine($"添加有效多媒体: {media.FileName}");
                        }
                        else
                        {
                            Console.WriteLine($"跳过无效多媒体: {media.FileName} (路径: {media.FilePath})");
                        }
                    }

                    // 只有当有有效多媒体时才显示
                    HasMedia = MediaList.Count > 0;
                    Console.WriteLine($"HasMedia: {HasMedia}");

                    if (HasMedia)
                    {
                        // 如果有视频，自动加载第一个
                        if (MediaList.Any(m => m.MediaType == "video"))
                        {
                            var firstVideo = MediaList.First(m => m.MediaType == "video");
                            SelectedMedia = firstVideo;
                            CurrentVideoPath = firstVideo.FilePath;
                            Console.WriteLine($"设置默认视频: {firstVideo.FileName}");
                        }
                        else if (MediaList.Count > 0)
                        {
                            SelectedMedia = MediaList.First();
                            Console.WriteLine($"设置默认多媒体: {SelectedMedia.FileName}");
                        }
                    }
                    else
                    {
                        SelectedMedia = null;
                        CurrentVideoPath = null;
                        Console.WriteLine("没有有效的多媒体资源");
                    }
                });
            }
            catch (Exception ex)
            {
                Console.WriteLine($"加载多媒体资源失败: {ex.Message}");
                // 出错时也设置为 false
                HasMedia = false;
            }
        }

        // 添加辅助方法获取完整路径
        private string GetFullPath(string filePath)
        {
            if (string.IsNullOrEmpty(filePath))
                return string.Empty;

            // 去掉开头的斜杠
            if (filePath.StartsWith("/") || filePath.StartsWith("\\"))
                filePath = filePath.Substring(1);

            // 如果是绝对路径，直接返回
            if (Path.IsPathRooted(filePath))
                return filePath;

            // 否则从程序目录查找
            return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, filePath);
        }


        // 修改重置显示方法 - 不要清空 SelectedGuidance
        private void ResetDisplay()
        {
            // 只重置步骤相关的内容，不要重置 SelectedGuidance
            Steps.Clear();
            MediaList.Clear();
            CurrentStepNumber = 1;
            TotalSteps = 0;
            UpdateStepNavigation();

            // 触发属性变更
            OnPropertyChanged(nameof(Steps));
            OnPropertyChanged(nameof(MediaList));

            Console.WriteLine($"=== ResetDisplay 完成 ===");
            Console.WriteLine($"Steps count: {Steps.Count}");
            Console.WriteLine($"MediaList count: {MediaList.Count}");
        }





        public void Dispose()
        {
            WeakReferenceMessenger.Default.Unregister<MaintenanceGuideMessage>(this);
            WeakReferenceMessenger.Default.Unregister<FaultCodeMessage>(this);
        }






        // 在 ViewModel 中添加
        [RelayCommand]
        void ShowDebugInfo()
        {
            Console.WriteLine("=== 调试信息 ===");
            Console.WriteLine($"SelectedFaultCode: {SelectedFaultCode?.Code ?? "null"}");
            Console.WriteLine($"SelectedGuidance: {SelectedGuidance?.Title ?? "null"}");
            Console.WriteLine($"Steps.Count: {Steps.Count}");
            Console.WriteLine($"Steps 的内容:");
            foreach (var step in Steps)
            {
                Console.WriteLine($"  - {step.StepNumber}: {step.StepTitle}");
            }
            Console.WriteLine($"CurrentStep: {CurrentStep?.StepTitle ?? "null"}");
            Console.WriteLine($"CurrentStepNumber: {CurrentStepNumber}");
            Console.WriteLine($"TotalSteps: {TotalSteps}");
            Console.WriteLine($"MediaList.Count: {MediaList.Count}");
            Console.WriteLine($"IsLoading: {IsLoading}");
            Console.WriteLine($"ShowFaultCodePanel: {ShowFaultCodePanel}");
            Console.WriteLine("=== 调试结束 ===");

            // 弹窗显示关键信息
            Application.Current.Dispatcher.Invoke(() =>
            {
                MessageBox.Show(
                    $"SelectedFaultCode: {SelectedFaultCode?.Code ?? "null"}\n" +
                    $"SelectedGuidance: {SelectedGuidance?.Title ?? "null"}\n" +
                    $"Steps.Count: {Steps.Count}\n" +
                    $"CurrentStep: {CurrentStep?.StepTitle ?? "null"}\n" +
                    $"MediaList.Count: {MediaList.Count}",
                    "调试信息",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
            });
        }


        [RelayCommand]
        void TestTotalSteps()
        {
            Console.WriteLine("=== 测试 TotalSteps ===");
            Console.WriteLine($"Steps.Count: {Steps.Count}");
            Console.WriteLine($"TotalSteps 属性值: {TotalSteps}");

            // 手动设置并通知
            if (Steps.Count > 0)
            {
                TotalSteps = Steps.Count;
                OnPropertyChanged(nameof(TotalSteps));
                Console.WriteLine($"已手动设置 TotalSteps = {TotalSteps}");
            }

            MessageBox.Show(
                $"Steps.Count = {Steps.Count}\n" +
                $"TotalSteps = {TotalSteps}",
                "TotalSteps 测试",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
        }

        [RelayCommand]
        void ForceRefreshAll()
        {
            Console.WriteLine("=== ForceRefreshAll 开始 ===");

            // 在UI线程上执行
            App.Current.Dispatcher.Invoke(() =>
            {
                Console.WriteLine($"Steps.Count: {Steps.Count}");
                Console.WriteLine($"TotalSteps: {TotalSteps}");
                Console.WriteLine($"CurrentStepNumber: {CurrentStepNumber}");
                Console.WriteLine($"ProgressText: {ProgressText}");

                // 强制触发所有属性变更通知
                OnPropertyChanged(nameof(Steps));
                OnPropertyChanged(nameof(TotalSteps));
                OnPropertyChanged(nameof(CurrentStepNumber));
                OnPropertyChanged(nameof(HasPreviousStep));
                OnPropertyChanged(nameof(HasNextStep));
                OnPropertyChanged(nameof(ProgressText));

                // 强制命令重新评估
                CommandManager.InvalidateRequerySuggested();

                // 重新计算导航状态
                UpdateStepNavigation();

                Console.WriteLine("ForceRefreshAll 完成");

                MessageBox.Show(
                    $"Steps.Count: {Steps.Count}\n" +
                    $"TotalSteps: {TotalSteps}\n" +
                    $"ProgressText: {ProgressText}\n" +
                    $"HasPreviousStep: {HasPreviousStep}\n" +
                    $"HasNextStep: {HasNextStep}",
                    "强制刷新结果",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
            });
        }
    }
}