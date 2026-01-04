using System.Collections.ObjectModel;
using System.Windows.Input;
using Microsoft.Win32;
using WindowsOptimizerWPF.Models;
using WindowsOptimizerWPF.Utils;

namespace WindowsOptimizerWPF.ViewModels;

public class StartupViewModel : ViewModelBase
{
    public ObservableCollection<StartupItemViewModel> StartupItems { get; } = [];

    public ICommand RefreshCommand { get; }
    public ICommand ToggleItemCommand { get; }

    public StartupViewModel()
    {
        RefreshCommand = new RelayCommand(async _ => await RefreshAsync());
        ToggleItemCommand = new RelayCommand<StartupItemViewModel>(ToggleItem);

        _ = RefreshAsync();
    }

    private async Task RefreshAsync()
    {
        IsBusy = true;
        StartupItems.Clear();

        try
        {
            await Task.Run(() =>
            {
                // 从注册表读取启动项 - HKCU
                ReadRegistryStartupItems(Registry.CurrentUser, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Run", StartupLocation.RegistryCurrentUser);

                // 从注册表读取启动项 - HKLM
                ReadRegistryStartupItems(Registry.LocalMachine, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Run", StartupLocation.RegistryLocalMachine);

                // 从启动文件夹读取
                ReadStartupFolderItems();
            });

            StatusMessage = $"找到 {StartupItems.Count} 个启动项";
        }
        finally
        {
            IsBusy = false;
        }
    }

    private void ReadRegistryStartupItems(RegistryKey rootKey, string subKeyPath, StartupLocation location)
    {
        try
        {
            using var key = rootKey.OpenSubKey(subKeyPath);
            if (key == null) return;

            foreach (var valueName in key.GetValueNames())
            {
                var value = key.GetValue(valueName)?.ToString();
                if (string.IsNullOrEmpty(value)) continue;

                var item = new StartupItemViewModel
                {
                    Id = $"{rootKey.Name}\\{subKeyPath}\\{valueName}",
                    Name = valueName,
                    Path = value,
                    Location = location,
                    IsEnabled = true
                };

                System.Windows.Application.Current?.Dispatcher.Invoke(() => StartupItems.Add(item));
            }

            // 检查禁用的启动项
            using var disabledKey = rootKey.OpenSubKey(subKeyPath.Replace("Run", @"Explorer\StartupApproved\Run"));
            if (disabledKey != null)
            {
                foreach (var valueName in disabledKey.GetValueNames())
                {
                    var data = disabledKey.GetValue(valueName) as byte[];
                    if (data != null && data.Length > 0)
                    {
                        var existingItem = StartupItems.FirstOrDefault(i => i.Name == valueName);
                        if (existingItem != null)
                        {
                            existingItem.IsEnabled = data[0] != 0x03;
                        }
                    }
                }
            }
        }
        catch { }
    }

    private void ReadStartupFolderItems()
    {
        var startupFolder = Environment.GetFolderPath(Environment.SpecialFolder.Startup);
        if (!Directory.Exists(startupFolder)) return;

        foreach (var file in Directory.GetFiles(startupFolder, "*.lnk"))
        {
            var item = new StartupItemViewModel
            {
                Id = file,
                Name = Path.GetFileNameWithoutExtension(file),
                Path = file,
                Location = StartupLocation.StartupFolder,
                IsEnabled = true
            };

            System.Windows.Application.Current?.Dispatcher.Invoke(() => StartupItems.Add(item));
        }
    }

    private void ToggleItem(StartupItemViewModel? item)
    {
        if (item == null) return;

        try
        {
            item.IsEnabled = !item.IsEnabled;

            if (item.Location == StartupLocation.StartupFolder)
            {
                // 对于启动文件夹，通过重命名来禁用
                var newPath = item.IsEnabled
                    ? item.Path.Replace(".disabled", "")
                    : item.Path + ".disabled";

                if (File.Exists(item.Path))
                {
                    File.Move(item.Path, newPath);
                    item.Path = newPath;
                }
            }
            else
            {
                // 对于注册表项，使用 StartupApproved 键
                var rootKey = item.Location == StartupLocation.RegistryCurrentUser
                    ? Registry.CurrentUser
                    : Registry.LocalMachine;

                var approvedPath = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run";
                using var key = rootKey.OpenSubKey(approvedPath, true) ?? rootKey.CreateSubKey(approvedPath);

                var data = new byte[12];
                data[0] = item.IsEnabled ? (byte)0x02 : (byte)0x03;
                key?.SetValue(item.Name, data, RegistryValueKind.Binary);
            }

            StatusMessage = $"{item.Name} 已{(item.IsEnabled ? "启用" : "禁用")}";
        }
        catch (Exception ex)
        {
            StatusMessage = $"操作失败: {ex.Message}";
            item.IsEnabled = !item.IsEnabled; // 回滚
        }
    }
}

public class StartupItemViewModel : ViewModelBase
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;

    private string _path = string.Empty;
    public string Path
    {
        get => _path;
        set => SetProperty(ref _path, value);
    }

    public StartupLocation Location { get; set; }

    private bool _isEnabled;
    public bool IsEnabled
    {
        get => _isEnabled;
        set => SetProperty(ref _isEnabled, value);
    }

    public string LocationDisplay => Location switch
    {
        StartupLocation.RegistryCurrentUser => "注册表 (当前用户)",
        StartupLocation.RegistryLocalMachine => "注册表 (本地计算机)",
        StartupLocation.StartupFolder => "启动文件夹",
        StartupLocation.TaskScheduler => "任务计划",
        _ => "未知"
    };
}
