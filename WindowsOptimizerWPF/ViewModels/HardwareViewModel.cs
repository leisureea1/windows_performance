using System.Collections.ObjectModel;
using System.Windows.Input;
using WindowsOptimizerWPF.Models;
using WindowsOptimizerWPF.Services.CoreWrapper;
using WindowsOptimizerWPF.Services.Interfaces;
using WindowsOptimizerWPF.Utils;

namespace WindowsOptimizerWPF.ViewModels;

public class HardwareViewModel : ViewModelBase
{
    private readonly IHardwareMonitorService _hardwareService;

    private HardwareSnapshot _snapshot = new();
    public HardwareSnapshot Snapshot
    {
        get => _snapshot;
        set => SetProperty(ref _snapshot, value);
    }

    public ObservableCollection<float> CpuHistory { get; } = [];
    public ObservableCollection<float> MemoryHistory { get; } = [];

    private bool _isMonitoring;
    public bool IsMonitoring
    {
        get => _isMonitoring;
        set => SetProperty(ref _isMonitoring, value);
    }

    public ICommand StartMonitoringCommand { get; }
    public ICommand StopMonitoringCommand { get; }
    public ICommand RefreshCommand { get; }

    public HardwareViewModel()
    {
        _hardwareService = new CoreHardwareService();

        StartMonitoringCommand = new RelayCommand(_ => StartMonitoring(), _ => !IsMonitoring);
        StopMonitoringCommand = new RelayCommand(_ => StopMonitoring(), _ => IsMonitoring);
        RefreshCommand = new RelayCommand(async _ => await RefreshAsync());

        StartMonitoring();
    }

    private void StartMonitoring()
    {
        IsMonitoring = true;
        _hardwareService.StartMonitoring(OnSnapshotUpdate, 1000);
        StatusMessage = "监控已启动";
    }

    private void StopMonitoring()
    {
        _hardwareService.StopMonitoring();
        IsMonitoring = false;
        StatusMessage = "监控已停止";
    }

    private void OnSnapshotUpdate(HardwareSnapshot snapshot)
    {
        System.Windows.Application.Current?.Dispatcher.Invoke(() =>
        {
            Snapshot = snapshot;

            // 保持历史记录最多60个点
            CpuHistory.Add(snapshot.Cpu.TotalUsage);
            if (CpuHistory.Count > 60) CpuHistory.RemoveAt(0);

            MemoryHistory.Add(snapshot.Memory.UsagePercent);
            if (MemoryHistory.Count > 60) MemoryHistory.RemoveAt(0);
        });
    }

    private async Task RefreshAsync()
    {
        IsBusy = true;
        try
        {
            Snapshot = await _hardwareService.GetSnapshotAsync();
        }
        finally
        {
            IsBusy = false;
        }
    }
}
