using WindowsOptimizerWPF.Models;

namespace WindowsOptimizerWPF.Services.Interfaces;

public interface IStartupService
{
    Task<IEnumerable<StartupItem>> GetStartupItemsAsync();
    Task<bool> ToggleStartupItemAsync(string itemId, bool enable);
}
