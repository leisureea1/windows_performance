using System.Collections.ObjectModel;
using System.Windows.Input;
using WindowsOptimizerWPF.Services.CoreWrapper;
using WindowsOptimizerWPF.Services.Interfaces;
using WindowsOptimizerWPF.Utils;

namespace WindowsOptimizerWPF.ViewModels;

public class CleanupViewModel : ViewModelBase
{
    private readonly ICleanupService _cleanupService;
    private CancellationTokenSource? _scanCts;

    public ObservableCollection<CleanupItemViewModel> Items { get; } = [];

    private long _totalSizeBytes;
    public long TotalSizeBytes
    {
        get => _totalSizeBytes;
        set
        {
            SetProperty(ref _totalSizeBytes, value);
            OnPropertyChanged(nameof(TotalSizeDisplay));
        }
    }

    public string TotalSizeDisplay => FormatSize(TotalSizeBytes);

    private bool _isScanning;
    public bool IsScanning
    {
        get => _isScanning;
        set => SetProperty(ref _isScanning, value);
    }

    public ICommand ScanCommand { get; }
    public ICommand CleanCommand { get; }
    public ICommand CancelCommand { get; }
    public ICommand SelectAllCommand { get; }

    public CleanupViewModel()
    {
        _cleanupService = new CoreCleanupService();
        ScanCommand = new RelayCommand(async _ => await ScanAsync());
        CleanCommand = new RelayCommand(async _ => await CleanAsync(), _ => Items.Any(i => i.IsSelected));
        CancelCommand = new RelayCommand(_ => _scanCts?.Cancel(), _ => IsScanning);
        SelectAllCommand = new RelayCommand(SelectAll);
    }

    private async Task ScanAsync()
    {
        IsScanning = true;
        Items.Clear();
        TotalSizeBytes = 0;
        _scanCts = new CancellationTokenSource();

        try
        {
            StatusMessage = "正在扫描...";
            var result = await _cleanupService.ScanAsync(_scanCts.Token);

            foreach (var item in result.Items)
            {
                Items.Add(new CleanupItemViewModel(item));
            }
            TotalSizeBytes = result.TotalSizeBytes;
            StatusMessage = $"扫描完成，发现 {Items.Count} 个文件，共 {TotalSizeDisplay}";
        }
        catch (OperationCanceledException)
        {
            StatusMessage = "扫描已取消";
        }
        finally
        {
            IsScanning = false;
            _scanCts?.Dispose();
            _scanCts = null;
        }
    }

    private async Task CleanAsync()
    {
        IsBusy = true;
        try
        {
            var selectedPaths = Items.Where(i => i.IsSelected).Select(i => i.Path).ToList();
            StatusMessage = $"正在清理 {selectedPaths.Count} 个文件...";

            int deleted = await _cleanupService.CleanAsync(selectedPaths, createBackup: true);

            // 移除已删除的项
            var deletedItems = Items.Where(i => i.IsSelected).ToList();
            foreach (var item in deletedItems)
            {
                Items.Remove(item);
            }

            TotalSizeBytes = Items.Sum(i => i.SizeBytes);
            StatusMessage = $"清理完成，已删除 {deleted} 个文件";
        }
        finally
        {
            IsBusy = false;
        }
    }

    private void SelectAll(object? parameter)
    {
        bool selectAll = parameter?.ToString() == "true";
        foreach (var item in Items)
        {
            item.IsSelected = selectAll;
        }
    }

    private static string FormatSize(long bytes)
    {
        string[] sizes = ["B", "KB", "MB", "GB"];
        int order = 0;
        double size = bytes;
        while (size >= 1024 && order < sizes.Length - 1)
        {
            order++;
            size /= 1024;
        }
        return $"{size:0.##} {sizes[order]}";
    }
}

public class CleanupItemViewModel : ViewModelBase
{
    public string Path { get; }
    public string Category { get; }
    public long SizeBytes { get; }
    public string SizeDisplay { get; }
    public string FileName => System.IO.Path.GetFileName(Path);

    private bool _isSelected = true;
    public bool IsSelected
    {
        get => _isSelected;
        set => SetProperty(ref _isSelected, value);
    }

    public CleanupItemViewModel(CleanupItem item)
    {
        Path = item.Path;
        Category = item.Category;
        SizeBytes = item.SizeBytes;
        SizeDisplay = FormatSize(item.SizeBytes);
        IsSelected = item.IsSelected;
    }

    private static string FormatSize(long bytes)
    {
        string[] sizes = ["B", "KB", "MB", "GB"];
        int order = 0;
        double size = bytes;
        while (size >= 1024 && order < sizes.Length - 1)
        {
            order++;
            size /= 1024;
        }
        return $"{size:0.##} {sizes[order]}";
    }
}
