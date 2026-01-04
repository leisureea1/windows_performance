namespace WindowsOptimizerWPF.Models;

public class HardwareSnapshot
{
    public DateTime Timestamp { get; set; } = DateTime.Now;
    public CpuInfo Cpu { get; set; } = new();
    public MemoryInfo Memory { get; set; } = new();
    public GpuInfo Gpu { get; set; } = new();
}

public class CpuInfo
{
    public string Name { get; set; } = string.Empty;
    public int CoreCount { get; set; }
    public float[] CoreUsages { get; set; } = [];
    public float TotalUsage { get; set; }
    public float Temperature { get; set; }
    public float Frequency { get; set; }
}

public class MemoryInfo
{
    public ulong TotalPhysicalMB { get; set; }
    public ulong AvailablePhysicalMB { get; set; }
    public float UsagePercent { get; set; }
    public ulong TotalVirtualMB { get; set; }
    public ulong AvailableVirtualMB { get; set; }
}

public class GpuInfo
{
    public string Name { get; set; } = string.Empty;
    public string DriverVersion { get; set; } = string.Empty;
    public float Usage { get; set; }
    public float Temperature { get; set; }
    public ulong TotalMemoryMB { get; set; }
    public ulong UsedMemoryMB { get; set; }
}
