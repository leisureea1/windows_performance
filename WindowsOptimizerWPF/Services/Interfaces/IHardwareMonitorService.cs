using WindowsOptimizerWPF.Models;

namespace WindowsOptimizerWPF.Services.Interfaces;

public interface IHardwareMonitorService
{
    Task<HardwareSnapshot> GetSnapshotAsync();
    Task<SystemInfo> GetSystemInfoAsync();
    void StartMonitoring(Action<HardwareSnapshot> onUpdate, int intervalMs = 1000);
    void StopMonitoring();
}
