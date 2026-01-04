namespace WindowsOptimizerWPF.Services.Interfaces;

public interface ICleanupService
{
    Task<CleanupScanResult> ScanAsync(CancellationToken cancellationToken = default);
    Task<int> CleanAsync(IEnumerable<string> filePaths, bool createBackup = true, CancellationToken cancellationToken = default);
}

public class CleanupScanResult
{
    public List<CleanupItem> Items { get; set; } = [];
    public long TotalSizeBytes { get; set; }
}

public class CleanupItem
{
    public string Path { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public long SizeBytes { get; set; }
    public bool IsSelected { get; set; } = true;
}
