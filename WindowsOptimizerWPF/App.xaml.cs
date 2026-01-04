using System.Windows;
using WindowsOptimizerWPF.Services;

namespace WindowsOptimizerWPF;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        
        // 初始化数据库
        LocalDataService.Instance.InitializeDatabase();
    }
}
