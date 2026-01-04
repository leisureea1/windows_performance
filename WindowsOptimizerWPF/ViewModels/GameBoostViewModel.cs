using System.Diagnostics;
using System.Windows.Input;
using WindowsOptimizerWPF.Services.CoreWrapper;
using WindowsOptimizerWPF.Utils;

namespace WindowsOptimizerWPF.ViewModels;

public class GameBoostViewModel : ViewModelBase
{
    private bool _isGameModeEnabled;
    public bool IsGameModeEnabled
    {
        get => _isGameModeEnabled;
        set
        {
            if (SetProperty(ref _isGameModeEnabled, value))
            {
                _ = ToggleGameModeAsync(value);
            }
        }
    }

    private string _selectedProcessName = string.Empty;
    public string SelectedProcessName
    {
        get => _selectedProcessName;
        set => SetProperty(ref _selectedProcessName, value);
    }

    private float _currentFps;
    public float CurrentFps
    {
        get => _currentFps;
        set => SetProperty(ref _currentFps, value);
    }

    public ICommand RefreshProcessesCommand { get; }
    public ICommand SetHighPriorityCommand { get; }

    public GameBoostViewModel()
    {
        RefreshProcessesCommand = new RelayCommand(_ => RefreshProcesses());
        SetHighPriorityCommand = new RelayCommand(SetHighPriority, _ => !string.IsNullOrEmpty(SelectedProcessName));
    }

    private async Task ToggleGameModeAsync(bool enable)
    {
        IsBusy = true;
        try
        {
            if (enable)
            {
                int result = NativeMethods.EnableGameMode(0);
                if (result != 0)
                {
                    // 托管代码回退：切换电源计划
                    await SwitchPowerPlanAsync(true);
                }
                StatusMessage = "游戏模式已启用";
            }
            else
            {
                int result = NativeMethods.DisableGameMode();
                if (result != 0)
                {
                    await SwitchPowerPlanAsync(false);
                }
                StatusMessage = "游戏模式已关闭";
            }
        }
        catch
        {
            await SwitchPowerPlanAsync(enable);
            StatusMessage = enable ? "游戏模式已启用（托管模式）" : "游戏模式已关闭";
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task SwitchPowerPlanAsync(bool highPerformance)
    {
        await Task.Run(() =>
        {
            try
            {
                // 高性能电源计划 GUID
                string planGuid = highPerformance
                    ? "8c5e7fda-e8bf-4a96-9a85-a6e23a8c635c"  // 高性能
                    : "381b4222-f694-41f0-9685-ff5bb260df2e"; // 平衡

                var psi = new ProcessStartInfo
                {
                    FileName = "powercfg",
                    Arguments = $"/setactive {planGuid}",
                    UseShellExecute = false,
                    CreateNoWindow = true
                };
                Process.Start(psi)?.WaitForExit();
            }
            catch { }
        });
    }

    private void RefreshProcesses()
    {
        // 刷新进程列表逻辑
    }

    private void SetHighPriority(object? parameter)
    {
        if (string.IsNullOrEmpty(SelectedProcessName)) return;

        try
        {
            var processes = Process.GetProcessesByName(SelectedProcessName);
            foreach (var process in processes)
            {
                process.PriorityClass = ProcessPriorityClass.High;
            }
            StatusMessage = $"已将 {SelectedProcessName} 设置为高优先级";
        }
        catch (Exception ex)
        {
            StatusMessage = $"设置优先级失败: {ex.Message}";
        }
    }
}
