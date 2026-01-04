#pragma once

#ifdef WINDOWSOPTIMIZERCORE_EXPORTS
#define DLL_EXPORT __declspec(dllexport)
#else
#define DLL_EXPORT __declspec(dllimport)
#endif

#include <Windows.h>

extern "C" {

// ============== 数据结构定义 ==============

typedef struct {
    wchar_t osVersion[128];
    unsigned long long totalPhysicalMemory;
    unsigned long long totalDiskSpace;
    wchar_t cpuName[64];
    int cpuCoreCount;
} SystemInfo;

typedef struct {
    float cpuUsage;
    float memoryUsage;
    float gpuUsage;
    long availableMemoryMB;
} PerfSnapshot;

typedef struct {
    wchar_t id[256];
    wchar_t name[256];
    wchar_t path[512];
    int location;
    int isEnabled;
} StartupItem;

// ============== 系统信息 ==============

DLL_EXPORT int GetSystemInfo(SystemInfo* outInfo);

// ============== 性能监控 ==============

DLL_EXPORT int GetPerformanceSnapshot(PerfSnapshot* snapshot);
DLL_EXPORT int GetCpuUsage(float* usagePercent, int coreCount);

// ============== 系统清理 ==============

DLL_EXPORT int ScanForJunkFiles(wchar_t*** outPathArray, int* outCount);
DLL_EXPORT int CleanJunkFiles(const wchar_t* pathArray[], int count, int createBackup);
DLL_EXPORT void FreeScanResult(wchar_t** pathArray, int count);

// ============== 游戏加速 ==============

DLL_EXPORT int EnableGameMode(int targetProcessId);
DLL_EXPORT int DisableGameMode();
DLL_EXPORT float GetCurrentFPS();

// ============== 启动项管理 ==============

DLL_EXPORT int EnumerateStartupItems(StartupItem* buffer, int* bufferSize);
DLL_EXPORT int ToggleStartupItem(const wchar_t* itemId, int enable);

// ============== 内存优化 ==============

DLL_EXPORT int OptimizeMemory();

// ============== 错误处理 ==============

DLL_EXPORT int GetLastCoreError(wchar_t* buffer, int bufferSize);

}
