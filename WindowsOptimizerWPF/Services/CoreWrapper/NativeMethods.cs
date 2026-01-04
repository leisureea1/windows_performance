using System.Runtime.InteropServices;

namespace WindowsOptimizerWPF.Services.CoreWrapper;

/// <summary>
/// P/Invoke 声明，用于调用 C++ 核心层 DLL
/// </summary>
public static class NativeMethods
{
    private const string CoreDll = "WindowsOptimizerCore.dll";

    #region 系统信息

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    public struct SystemInfoStruct
    {
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
        public string OsVersion;
        public ulong TotalPhysicalMemory;
        public ulong TotalDiskSpace;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 64)]
        public string CpuName;
        public int CpuCoreCount;
    }

    [DllImport(CoreDll, CallingConvention = CallingConvention.Cdecl)]
    public static extern int GetSystemInfo(out SystemInfoStruct info);

    #endregion

    #region 性能监控

    [StructLayout(LayoutKind.Sequential)]
    public struct PerfSnapshotStruct
    {
        public float CpuUsage;
        public float MemoryUsage;
        public float GpuUsage;
        public int AvailableMemoryMB;
    }

    [DllImport(CoreDll, CallingConvention = CallingConvention.Cdecl)]
    public static extern int GetPerformanceSnapshot(out PerfSnapshotStruct snapshot);

    [DllImport(CoreDll, CallingConvention = CallingConvention.Cdecl)]
    public static extern int GetCpuUsage([Out] float[] usagePercent, int coreCount);

    #endregion

    #region 系统清理

    [DllImport(CoreDll, CallingConvention = CallingConvention.Cdecl, CharSet = CharSet.Unicode)]
    public static extern int ScanForJunkFiles(out IntPtr pathArray, out int count);

    [DllImport(CoreDll, CallingConvention = CallingConvention.Cdecl, CharSet = CharSet.Unicode)]
    public static extern int CleanJunkFiles([In] string[] pathArray, int count, int createBackup);

    [DllImport(CoreDll, CallingConvention = CallingConvention.Cdecl)]
    public static extern void FreeScanResult(IntPtr pathArray, int count);

    #endregion

    #region 游戏加速

    [DllImport(CoreDll, CallingConvention = CallingConvention.Cdecl)]
    public static extern int EnableGameMode(int targetProcessId);

    [DllImport(CoreDll, CallingConvention = CallingConvention.Cdecl)]
    public static extern int DisableGameMode();

    [DllImport(CoreDll, CallingConvention = CallingConvention.Cdecl)]
    public static extern float GetCurrentFPS();

    #endregion

    #region 启动项管理

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    public struct StartupItemStruct
    {
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)]
        public string Id;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)]
        public string Name;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 512)]
        public string Path;
        public int Location;
        public int IsEnabled;
    }

    [DllImport(CoreDll, CallingConvention = CallingConvention.Cdecl, CharSet = CharSet.Unicode)]
    public static extern int EnumerateStartupItems([Out] StartupItemStruct[] buffer, ref int bufferSize);

    [DllImport(CoreDll, CallingConvention = CallingConvention.Cdecl, CharSet = CharSet.Unicode)]
    public static extern int ToggleStartupItem([MarshalAs(UnmanagedType.LPWStr)] string itemId, int enable);

    #endregion

    #region 内存优化

    [DllImport(CoreDll, CallingConvention = CallingConvention.Cdecl)]
    public static extern int OptimizeMemory();

    #endregion

    #region 错误处理

    [DllImport(CoreDll, CallingConvention = CallingConvention.Cdecl, CharSet = CharSet.Unicode)]
    public static extern int GetLastCoreError([Out] char[] buffer, int bufferSize);

    #endregion
}
