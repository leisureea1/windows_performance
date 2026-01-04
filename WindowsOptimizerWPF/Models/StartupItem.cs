namespace WindowsOptimizerWPF.Models;

public class StartupItem
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Path { get; set; } = string.Empty;
    public string Publisher { get; set; } = string.Empty;
    public StartupLocation Location { get; set; }
    public bool IsEnabled { get; set; }
}

public enum StartupLocation
{
    RegistryCurrentUser,
    RegistryLocalMachine,
    StartupFolder,
    TaskScheduler
}
