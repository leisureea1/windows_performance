namespace WindowsOptimizerWPF.Models;

public class SystemInfo
{
    public string OsVersion { get; set; } = string.Empty;
    public string ComputerName { get; set; } = string.Empty;
    public string UserName { get; set; } = string.Empty;
    public ulong TotalPhysicalMemoryMB { get; set; }
    public ulong TotalDiskSpaceGB { get; set; }
    public string CpuName { get; set; } = string.Empty;
    public int CpuCoreCount { get; set; }
    public TimeSpan SystemUptime { get; set; }
}
