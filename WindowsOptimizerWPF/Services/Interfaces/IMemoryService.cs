using WindowsOptimizerWPF.Models;

namespace WindowsOptimizerWPF.Services.Interfaces;

public interface IMemoryService
{
    Task<MemoryInfo> GetMemoryInfoAsync();
    Task<bool> OptimizeMemoryAsync();
    Task<IEnumerable<ProcessInfo>> GetProcessesAsync();
    Task<bool> SuspendProcessAsync(int processId);
    Task<bool> ResumeProcessAsync(int processId);
}
