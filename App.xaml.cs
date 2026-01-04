using ControlzEx.Theming;
using Microsoft.Extensions.DependencyInjection;
using System.Configuration;
using System.Data;
using System.Windows;
using System.Windows.Media;
using ZHApp.Services;
using ZHApp.ViewModels;
using ZHApp.Views;
using System.Reflection;
using System.Linq;

namespace ZHApp
{
    /// <summary>
    /// Interaction logic for App.xaml
    /// </summary>
    public partial class App : Application
    {
        // https://learn.microsoft.com/zh-cn/dotnet/communitytoolkit/mvvm/ioc

        public new static App Current => (App)Application.Current;

        public IServiceProvider Services { get; private set; }

        public App()
        {
            Services = ConfigureService();
        }

        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            // 全局异常处理
            AppDomain.CurrentDomain.UnhandledException += (sender, args) =>
            {
                Exception ex = (Exception)args.ExceptionObject;
                MessageBox.Show($"未处理的异常: {ex.Message}\n{ex.StackTrace}",
                    "致命错误", MessageBoxButton.OK, MessageBoxImage.Error);
            };

            DispatcherUnhandledException += (sender, args) =>
            {
                args.Handled = true;
                MessageBox.Show($"UI线程异常: {args.Exception.Message}\n{args.Exception.StackTrace}",
                    "UI错误", MessageBoxButton.OK, MessageBoxImage.Error);
            };

            // 切换主题
            ThemeManager.Current.ChangeTheme(this, ThemeManager.Current.AddTheme(
                RuntimeThemeGenerator.Current.GenerateRuntimeTheme("Light", Color.FromRgb(207, 216, 220))
                ));

            // 启动窗体
            try
            {
                Services.GetService<ShellView>()?.Show();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"启动失败: {ex.Message}\n{ex.StackTrace}",
                    "启动错误", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // 依赖注入
        private IServiceProvider ConfigureService()
        {
            var services = new ServiceCollection();

            // 注册服务
            // 注册日志服务
            services.AddSingleton<ILoggerService, LoggerService>();
            services.AddSingleton<UserSession>();
            services.AddSingleton<IMqttClientService, MqttClientService>();
            services.AddSingleton<ICameraService, DahuaCameraService>();
            services.AddSingleton<IDeviceService, DeviceService>();

            // 注册 ViewModel（特别注意生命周期）
            services.AddSingleton<IndexViewModel>();           // 单例，因为只有一个列表页
            services.AddTransient<MaintenanceGuideViewModel>(); // 改为瞬时，每次导航新建实例
            services.AddTransient<DeviceItemViewModel>();      // 瞬时，每个设备详情页独立

            // 注册主要的 View
            services.AddSingleton<ShellView>();
            services.AddSingleton<MainView>();
            services.AddSingleton<LoginView>();
            services.AddSingleton<UserView>();

            // 重要：IndexView 和 MaintenanceGuideView 使用单例
            services.AddSingleton<IndexView>();
            services.AddSingleton<MaintenanceGuideView>(); // 保持单例，但 ViewModel 是瞬时的

            // DeviceItemView 使用瞬时，因为每个设备需要不同的实例
            services.AddTransient<DeviceItemView>();


            // 注册其他 View 和 ViewModel（保持自动发现机制）
            RegisterRemainingViewsAndViewModels(services);

            return services.BuildServiceProvider();
        }

        // 注册剩余的 View 和 ViewModel
        private void RegisterRemainingViewsAndViewModels(ServiceCollection services)
        {
            var assembly = typeof(App).Assembly;

            // 已经手动注册的 View，避免重复注册
            var manuallyRegisteredViews = new string[]
            {
                "ShellView",
                "MainView",
                "LoginView",
                "UserView",
                "IndexView",
                "DeviceItemView",
                "MaintenanceGuideView"
            };

            // 已经手动注册的 ViewModel，避免重复注册
            var manuallyRegisteredViewModels = new string[]
            {
                "IndexViewModel",
                "DeviceItemViewModel",
                "MaintenanceGuideViewModel"
            };

            // 查找并注册其他 View
            var viewTypes = assembly.GetTypes()
                .Where(t => t.Name.EndsWith("View") &&
                           !t.IsAbstract &&
                           !manuallyRegisteredViews.Contains(t.Name))
                .ToList();

            foreach (var viewType in viewTypes)
            {
                // 注册 View
                services.AddSingleton(viewType);
                Console.WriteLine($"自动注册 View: {viewType.Name}");

                // 查找并注册对应的 ViewModel
                var viewModelName = $"{viewType.Namespace.Replace(".Views", ".ViewModels")}.{viewType.Name}Model";
                var viewModelType = assembly.GetTypes()
                    .FirstOrDefault(t => t.FullName == viewModelName);

                if (viewModelType != null && !manuallyRegisteredViewModels.Contains(viewModelType.Name))
                {
                    services.AddSingleton(viewModelType);
                    Console.WriteLine($"自动注册 ViewModel: {viewModelType.Name}");
                }
            }

            // 注册 ViewModel（确保没有重复）
            var viewModelTypes = assembly.GetTypes()
                .Where(t => t.Name.EndsWith("ViewModel") &&
                           !t.IsAbstract &&
                           !manuallyRegisteredViewModels.Contains(t.Name))
                .ToList();

            foreach (var viewModelType in viewModelTypes)
            {
                if (!services.Any(s => s.ServiceType == viewModelType))
                {
                    services.AddSingleton(viewModelType);
                    Console.WriteLine($"补充注册 ViewModel: {viewModelType.Name}");
                }
            }
        }
    }
}