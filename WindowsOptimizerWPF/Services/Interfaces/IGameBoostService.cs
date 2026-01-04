namespace WindowsOptimizerWPF.Services.Interfaces;

public interface IGameBoostService
{
    bool IsGameModeEnabled { get; }
    Task<bool> EnableGameModeAsync(int? targetProcessId = null);
    Task<bool> DisableGameModeAsync();
    Task<float> GetCurrentFpsAsync();
    Task<IEnumerable<string>> GetKillListAsync();
    Task SetKillListAsync(IEnumerable<string> processNames);
}
