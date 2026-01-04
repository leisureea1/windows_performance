using System.Diagnostics;
using System.Management;
using WindowsOptimizerWPF.Models;
using WindowsOptimizerWPF.Services.Interfaces;

namespace WindowsOptimizerWPF.Services.CoreWrapper;

public class CoreHardwareService : IHardwareMonitorService
{
    private CancellationTokenSource? _monitoringCts;
    private PerformanceCounter? _cpuCounter;

    public async Task<SystemInfo> GetSystemInfoAsync()
    {
        return await Task.Run(() =>
        {
            var info = new SystemInfo();

            try
            {
                // 尝试调用 C++ DLL
                int result = NativeMethods.GetSystemInfo(out var nativeInfo);
                if (result == 0)
                {
                    info.OsVersion = nativeInfo.OsVersion;
                    info.TotalPhysicalMemoryMB = nativeInfo.TotalPhysicalMemory / (1024 * 1024);
                    info.TotalDiskSpaceGB = nativeInfo.TotalDiskSpace / (1024 * 1024 * 1024);
                    info.CpuName = nativeInfo.CpuName;
                    info.CpuCoreCount = nativeInfo.CpuCoreCount;
                    return info;
                }
            }
            catch { }

            // 托管代码回退
            info.ComputerName = Environment.MachineName;
            info.UserName = Environment.UserName;
            info.OsVersion = Environment.OSVersion.VersionString;
            info.CpuCoreCount = Environment.ProcessorCount;

            try
            {
                using var searcher = new ManagementObjectSearcher("SELECT * FROM Win32_Processor");
                foreach (var obj in searcher.Get())
                {
                    info.CpuName = obj["Name"]?.ToString() ?? "Unknown";
                    break;
                }
            }
            catch { info.CpuName = "Unknown"; }

            try
            {
                using var searcher = new ManagementObjectSearcher("SELECT * FROM Win32_ComputerSystem");
                foreach (var obj in searcher.Get())
                {
                    info.TotalPhysicalMemoryMB = Convert.ToUInt64(obj["TotalPhysicalMemory"]) / (1024 * 1024);
                    break;
                }
            }
            catch { }

            return info;
        });
    }

    public async Task<HardwareSnapshot> GetSnapshotAsync()
    {
        return await Task.Run(() =>
        {
            var snapshot = new HardwareSnapshot();

            try
            {
                int result = NativeMethods.GetPerformanceSnapshot(out var nativeSnapshot);
                if (result == 0)
                {
                    snapshot.Cpu.TotalUsage = nativeSnapshot.CpuUsage;
                    snapshot.Memory.UsagePercent = nativeSnapshot.MemoryUsage;
                    snapshot.Memory.AvailablePhysicalMB = (ulong)nativeSnapshot.AvailableMemoryMB;
                    snapshot.Gpu.Usage = nativeSnapshot.GpuUsage;
                    return snapshot;
                }
            }
            catch { }

            // 托管代码回退
            GetCpuUsageManaged(snapshot);
            GetMemoryInfoManaged(snapshot);
            GetGpuInfoManaged(snapshot);

            return snapshot;
        });
    }

    private void GetCpuUsageManaged(HardwareSnapshot snapshot)
    {
        try
        {
            _cpuCounter ??= new PerformanceCounter("Processor", "% Processor Time", "_Total");
            snapshot.Cpu.TotalUsage = _cpuCounter.NextValue();
        }
        catch { }
    }

    private void GetMemoryInfoManaged(HardwareSnapshot snapshot)
    {
        try
        {
            using var searcher = new ManagementObjectSearcher("SELECT * FROM Win32_OperatingSystem");
            foreach (var obj in searcher.Get())
            {
                var totalMem = Convert.ToUInt64(obj["TotalVisibleMemorySize"]) / 1024;
                var freeMem = Convert.ToUInt64(obj["FreePhysicalMemory"]) / 1024;
                snapshot.Memory.TotalPhysicalMB = totalMem;
                snapshot.Memory.AvailablePhysicalMB = freeMem;
                snapshot.Memory.UsagePercent = (float)(totalMem - freeMem) / totalMem * 100;
                break;
            }
        }
        catch { }
    }

    private void GetGpuInfoManaged(HardwareSnapshot snapshot)
    {
        try
        {
            using var searcher = new ManagementObjectSearcher("SELECT * FROM Win32_VideoController");
            foreach (var obj in searcher.Get())
            {
                snapshot.Gpu.Name = obj["Name"]?.ToString() ?? "Unknown";
                snapshot.Gpu.DriverVersion = obj["DriverVersion"]?.ToString() ?? "Unknown";
                break;
            }
        }
        catch { }
    }

    public void StartMonitoring(Action<HardwareSnapshot> onUpdate, int intervalMs = 1000)
    {
        StopMonitoring();
        _monitoringCts = new CancellationTokenSource();
        var token = _monitoringCts.Token;

        Task.Run(async () =>
        {
            while (!token.IsCancellationRequested)
            {
                try
                {
                    var snapshot = await GetSnapshotAsync();
                    onUpdate(snapshot);
                }
                catch { }
                await Task.Delay(intervalMs, token);
            }
        }, token);
    }

    public void StopMonitoring()
    {
        _monitoringCts?.Cancel();
        _monitoringCts?.Dispose();
        _monitoringCts = null;
    }
}
