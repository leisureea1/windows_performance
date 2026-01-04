using System.Runtime.InteropServices;
using WindowsOptimizerWPF.Services.Interfaces;

namespace WindowsOptimizerWPF.Services.CoreWrapper;

public class CoreCleanupService : ICleanupService
{
    public async Task<CleanupScanResult> ScanAsync(CancellationToken cancellationToken = default)
    {
        return await Task.Run(() =>
        {
            var result = new CleanupScanResult();

            try
            {
                int errorCode = NativeMethods.ScanForJunkFiles(out IntPtr pathArrayPtr, out int count);
                if (errorCode != 0 || pathArrayPtr == IntPtr.Zero)
                {
                    return result;
                }

                try
                {
                    var ptrArray = new IntPtr[count];
                    Marshal.Copy(pathArrayPtr, ptrArray, 0, count);

                    foreach (var ptr in ptrArray)
                    {
                        if (cancellationToken.IsCancellationRequested) break;

                        var path = Marshal.PtrToStringUni(ptr);
                        if (!string.IsNullOrEmpty(path))
                        {
                            var fileInfo = new System.IO.FileInfo(path);
                            if (fileInfo.Exists)
                            {
                                result.Items.Add(new CleanupItem
                                {
                                    Path = path,
                                    Category = GetCategory(path),
                                    SizeBytes = fileInfo.Length
                                });
                                result.TotalSizeBytes += fileInfo.Length;
                            }
                        }
                    }
                }
                finally
                {
                    NativeMethods.FreeScanResult(pathArrayPtr, count);
                }
            }
            catch
            {
                // 如果 DLL 不可用，使用托管代码实现
                ScanWithManagedCode(result, cancellationToken);
            }

            return result;
        }, cancellationToken);
    }

    private void ScanWithManagedCode(CleanupScanResult result, CancellationToken cancellationToken)
    {
        var tempPaths = new[]
        {
            Environment.GetEnvironmentVariable("TEMP") ?? Path.GetTempPath(),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "Temp"),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Temp")
        };

        foreach (var tempPath in tempPaths)
        {
            if (cancellationToken.IsCancellationRequested) break;
            if (!Directory.Exists(tempPath)) continue;

            try
            {
                foreach (var file in Directory.EnumerateFiles(tempPath, "*", SearchOption.AllDirectories))
                {
                    if (cancellationToken.IsCancellationRequested) break;
                    try
                    {
                        var fileInfo = new FileInfo(file);
                        result.Items.Add(new CleanupItem
                        {
                            Path = file,
                            Category = "临时文件",
                            SizeBytes = fileInfo.Length
                        });
                        result.TotalSizeBytes += fileInfo.Length;
                    }
                    catch { }
                }
            }
            catch { }
        }
    }

    private static string GetCategory(string path)
    {
        if (path.Contains("Temp", StringComparison.OrdinalIgnoreCase))
            return "临时文件";
        if (path.Contains("Cache", StringComparison.OrdinalIgnoreCase))
            return "缓存文件";
        if (path.Contains("Log", StringComparison.OrdinalIgnoreCase))
            return "日志文件";
        return "其他";
    }

    public async Task<int> CleanAsync(IEnumerable<string> filePaths, bool createBackup = true, CancellationToken cancellationToken = default)
    {
        return await Task.Run(() =>
        {
            var paths = filePaths.ToArray();
            int deletedCount = 0;

            try
            {
                int result = NativeMethods.CleanJunkFiles(paths, paths.Length, createBackup ? 1 : 0);
                if (result >= 0) return result;
            }
            catch { }

            // 托管代码回退
            foreach (var path in paths)
            {
                if (cancellationToken.IsCancellationRequested) break;
                try
                {
                    if (File.Exists(path))
                    {
                        File.Delete(path);
                        deletedCount++;
                    }
                }
                catch { }
            }

            return deletedCount;
        }, cancellationToken);
    }
}
