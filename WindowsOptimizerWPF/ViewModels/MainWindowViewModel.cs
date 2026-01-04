using System.Windows.Input;
using WindowsOptimizerWPF.Models;
using WindowsOptimizerWPF.Services.CoreWrapper;
using WindowsOptimizerWPF.Services.Interfaces;
using WindowsOptimizerWPF.Utils;

namespace WindowsOptimizerWPF.ViewModels;

public class MainWindowViewModel : ViewModelBase
{
    private readonly IHardwareMonitorService _hardwareService;

    private ViewModelBase? _currentView;
    public ViewModelBase? CurrentView
    {
        get => _currentView;
        set => SetProperty(ref _currentView, value);
    }

    private string _currentViewName = "仪表盘";
    public string CurrentViewName
    {
        get => _currentViewName;
        set => SetProperty(ref _currentViewName, value);
    }

    private SystemInfo _systemInfo = new();
    public SystemInfo SystemInfo
    {
        get => _systemInfo;
        set => SetProperty(ref _systemInfo, value);
    }

    private HardwareSnapshot _hardwareSnapshot = new();
    public HardwareSnapshot HardwareSnapshot
    {
        get => _hardwareSnapshot;
        set => SetProperty(ref _hardwareSnapshot, value);
    }

    public ICommand NavigateCommand { get; }
    public ICommand RefreshCommand { get; }

    // 子 ViewModel
    public CleanupViewModel CleanupViewModel { get; }
    public GameBoostViewModel GameBoostViewModel { get; }
    public MemoryViewModel MemoryViewModel { get; }
    public StartupViewModel StartupViewModel { get; }
    public HardwareViewModel HardwareViewModel { get; }

    public MainWindowViewModel()
    {
        _hardwareService = new CoreHardwareService();

        CleanupViewModel = new CleanupViewModel();
        GameBoostViewModel = new GameBoostViewModel();
        MemoryViewModel = new MemoryViewModel();
        StartupViewModel = new StartupViewModel();
        HardwareViewModel = new HardwareViewModel();

        NavigateCommand = new RelayCommand(Navigate);
        RefreshCommand = new RelayCommand(async _ => await RefreshDataAsync());

        _ = InitializeAsync();
    }

    private async Task InitializeAsync()
    {
        SystemInfo = await _hardwareService.GetSystemInfoAsync();
        _hardwareService.StartMonitoring(snapshot =>
        {
            System.Windows.Application.Current?.Dispatcher.Invoke(() =>
            {
                HardwareSnapshot = snapshot;
            });
        });
    }

    private void Navigate(object? parameter)
    {
        if (parameter is not string viewName) return;

        CurrentViewName = viewName;
        CurrentView = viewName switch
        {
            "仪表盘" => null,
            "系统清理" => CleanupViewModel,
            "游戏加速" => GameBoostViewModel,
            "内存优化" => MemoryViewModel,
            "启动管理" => StartupViewModel,
            "硬件监控" => HardwareViewModel,
            _ => null
        };
    }

    private async Task RefreshDataAsync()
    {
        IsBusy = true;
        try
        {
            SystemInfo = await _hardwareService.GetSystemInfoAsync();
            HardwareSnapshot = await _hardwareService.GetSnapshotAsync();
        }
        finally
        {
            IsBusy = false;
        }
    }
}
