namespace WindowsOptimizerWPF.Models;

public class ProcessInfo
{
    public int ProcessId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public double MemoryUsageMB { get; set; }
    public double CpuUsage { get; set; }
    public bool IsSystemProcess { get; set; }
}
