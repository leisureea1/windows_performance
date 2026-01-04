using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows.Input;
using WindowsOptimizerWPF.Models;
using WindowsOptimizerWPF.Utils;

namespace WindowsOptimizerWPF.ViewModels;

public class MemoryViewModel : ViewModelBase
{
    public ObservableCollection<ProcessInfo> Processes { get; } = [];

    private MemoryInfo _memoryInfo = new();
    public MemoryInfo MemoryInfo
    {
        get => _memoryInfo;
        set => SetProperty(ref _memoryInfo, value);
    }

    public ICommand OptimizeCommand { get; }
    public ICommand RefreshCommand { get; }
    public ICommand EndProcessCommand { get; }

    public MemoryViewModel()
    {
        OptimizeCommand = new RelayCommand(async _ => await OptimizeMemoryAsync());
        RefreshCommand = new RelayCommand(async _ => await RefreshAsync());
        EndProcessCommand = new RelayCommand<ProcessInfo>(EndProcess);

        _ = RefreshAsync();
    }

    private async Task RefreshAsync()
    {
        IsBusy = true;
        try
        {
            await Task.Run(() =>
            {
                // 获取内存信息
                var memStatus = new MEMORYSTATUSEX { dwLength = (uint)Marshal.SizeOf<MEMORYSTATUSEX>() };
                if (GlobalMemoryStatusEx(ref memStatus))
                {
                    MemoryInfo = new MemoryInfo
                    {
                        TotalPhysicalMB = memStatus.ullTotalPhys / (1024 * 1024),
                        AvailablePhysicalMB = memStatus.ullAvailPhys / (1024 * 1024),
                        UsagePercent = memStatus.dwMemoryLoad
                    };
                }

                // 获取进程列表
                System.Windows.Application.Current?.Dispatcher.Invoke(() => Processes.Clear());

                var processes = Process.GetProcesses()
                    .Where(p => p.WorkingSet64 > 10 * 1024 * 1024) // 只显示占用超过10MB的进程
                    .OrderByDescending(p => p.WorkingSet64)
                    .Take(50);

                foreach (var p in processes)
                {
                    try
                    {
                        var info = new ProcessInfo
                        {
                            ProcessId = p.Id,
                            Name = p.ProcessName,
                            MemoryUsageMB = p.WorkingSet64 / (1024.0 * 1024.0),
                            IsSystemProcess = IsSystemProcess(p.ProcessName)
                        };
                        System.Windows.Application.Current?.Dispatcher.Invoke(() => Processes.Add(info));
                    }
                    catch { }
                }
            });
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task OptimizeMemoryAsync()
    {
        IsBusy = true;
        StatusMessage = "正在优化内存...";
        try
        {
            await Task.Run(() =>
            {
                // 清理工作集
                EmptyWorkingSet(Process.GetCurrentProcess().Handle);

                // 尝试清理系统缓存（需要管理员权限）
                try
                {
                    SetProcessWorkingSetSize(Process.GetCurrentProcess().Handle, -1, -1);
                }
                catch { }
            });

            await RefreshAsync();
            StatusMessage = "内存优化完成";
        }
        finally
        {
            IsBusy = false;
        }
    }

    private void EndProcess(ProcessInfo? processInfo)
    {
        if (processInfo == null || processInfo.IsSystemProcess) return;

        try
        {
            var process = Process.GetProcessById(processInfo.ProcessId);
            process.Kill();
            Processes.Remove(processInfo);
            StatusMessage = $"已结束进程: {processInfo.Name}";
        }
        catch (Exception ex)
        {
            StatusMessage = $"无法结束进程: {ex.Message}";
        }
    }

    private static bool IsSystemProcess(string name)
    {
        var systemProcesses = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "System", "smss", "csrss", "wininit", "services", "lsass",
            "svchost", "dwm", "explorer", "winlogon", "fontdrvhost"
        };
        return systemProcesses.Contains(name);
    }

    #region Native Methods

    [StructLayout(LayoutKind.Sequential)]
    private struct MEMORYSTATUSEX
    {
        public uint dwLength;
        public uint dwMemoryLoad;
        public ulong ullTotalPhys;
        public ulong ullAvailPhys;
        public ulong ullTotalPageFile;
        public ulong ullAvailPageFile;
        public ulong ullTotalVirtual;
        public ulong ullAvailVirtual;
        public ulong ullAvailExtendedVirtual;
    }

    [DllImport("kernel32.dll")]
    private static extern bool GlobalMemoryStatusEx(ref MEMORYSTATUSEX lpBuffer);

    [DllImport("kernel32.dll")]
    private static extern bool SetProcessWorkingSetSize(IntPtr hProcess, int dwMinimumWorkingSetSize, int dwMaximumWorkingSetSize);

    [DllImport("psapi.dll")]
    private static extern bool EmptyWorkingSet(IntPtr hProcess);

    #endregion
}
