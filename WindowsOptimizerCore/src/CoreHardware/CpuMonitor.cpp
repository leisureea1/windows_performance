#include "../Exports/OptimizerExports.h"
#include "../CoreCommon/Logger.h"
#include "../CoreCommon/ErrorCode.h"
#include <Pdh.h>
#include <comdef.h>
#include <Wbemidl.h>
#include <string>

#pragma comment(lib, "pdh.lib")
#pragma comment(lib, "wbemuuid.lib")

static PDH_HQUERY g_cpuQuery = NULL;
static PDH_HCOUNTER g_cpuTotal = NULL;
static bool g_pdhInitialized = false;

static bool InitializePdh() {
    if (g_pdhInitialized) return true;

    if (PdhOpenQuery(NULL, 0, &g_cpuQuery) != ERROR_SUCCESS) {
        return false;
    }

    if (PdhAddEnglishCounterW(g_cpuQuery, L"\\Processor(_Total)\\% Processor Time", 0, &g_cpuTotal) != ERROR_SUCCESS) {
        PdhCloseQuery(g_cpuQuery);
        return false;
    }

    PdhCollectQueryData(g_cpuQuery);
    g_pdhInitialized = true;
    return true;
}

int GetSystemInfo(SystemInfo* outInfo) {
    if (!outInfo) {
        return ErrorCode::INVALID_PARAMETER;
    }

    memset(outInfo, 0, sizeof(SystemInfo));

    // 获取操作系统版本
    OSVERSIONINFOEXW osvi = { sizeof(osvi) };
    typedef NTSTATUS(WINAPI* RtlGetVersionPtr)(PRTL_OSVERSIONINFOW);
    HMODULE hNtdll = GetModuleHandleW(L"ntdll.dll");
    if (hNtdll) {
        auto RtlGetVersion = (RtlGetVersionPtr)GetProcAddress(hNtdll, "RtlGetVersion");
        if (RtlGetVersion) {
            RtlGetVersion((PRTL_OSVERSIONINFOW)&osvi);
        }
    }
    swprintf_s(outInfo->osVersion, L"Windows %d.%d.%d", 
        osvi.dwMajorVersion, osvi.dwMinorVersion, osvi.dwBuildNumber);

    // 获取内存信息
    MEMORYSTATUSEX memStatus = { sizeof(memStatus) };
    if (GlobalMemoryStatusEx(&memStatus)) {
        outInfo->totalPhysicalMemory = memStatus.ullTotalPhys;
    }

    // 获取磁盘信息
    ULARGE_INTEGER freeBytesAvailable, totalBytes, totalFreeBytes;
    if (GetDiskFreeSpaceExW(L"C:\\", &freeBytesAvailable, &totalBytes, &totalFreeBytes)) {
        outInfo->totalDiskSpace = totalBytes.QuadPart;
    }

    // 获取CPU信息
    outInfo->cpuCoreCount = GetActiveProcessorCount(ALL_PROCESSOR_GROUPS);

    // 使用WMI获取CPU名称
    HRESULT hr = CoInitializeEx(0, COINIT_MULTITHREADED);
    if (SUCCEEDED(hr)) {
        IWbemLocator* pLoc = NULL;
        hr = CoCreateInstance(CLSID_WbemLocator, 0, CLSCTX_INPROC_SERVER, 
            IID_IWbemLocator, (LPVOID*)&pLoc);

        if (SUCCEEDED(hr)) {
            IWbemServices* pSvc = NULL;
            hr = pLoc->ConnectServer(_bstr_t(L"ROOT\\CIMV2"), NULL, NULL, 0, 
                NULL, 0, 0, &pSvc);

            if (SUCCEEDED(hr)) {
                hr = CoSetProxyBlanket(pSvc, RPC_C_AUTHN_WINNT, RPC_C_AUTHZ_NONE, 
                    NULL, RPC_C_AUTHN_LEVEL_CALL, RPC_C_IMP_LEVEL_IMPERSONATE, NULL, EOAC_NONE);

                IEnumWbemClassObject* pEnumerator = NULL;
                hr = pSvc->ExecQuery(bstr_t("WQL"), 
                    bstr_t("SELECT Name FROM Win32_Processor"),
                    WBEM_FLAG_FORWARD_ONLY | WBEM_FLAG_RETURN_IMMEDIATELY, NULL, &pEnumerator);

                if (SUCCEEDED(hr)) {
                    IWbemClassObject* pclsObj = NULL;
                    ULONG uReturn = 0;

                    if (pEnumerator->Next(WBEM_INFINITE, 1, &pclsObj, &uReturn) == S_OK) {
                        VARIANT vtProp;
                        hr = pclsObj->Get(L"Name", 0, &vtProp, 0, 0);
                        if (SUCCEEDED(hr) && vtProp.vt == VT_BSTR) {
                            wcsncpy_s(outInfo->cpuName, vtProp.bstrVal, 63);
                        }
                        VariantClear(&vtProp);
                        pclsObj->Release();
                    }
                    pEnumerator->Release();
                }
                pSvc->Release();
            }
            pLoc->Release();
        }
        CoUninitialize();
    }

    return ErrorCode::SUCCESS;
}

int GetPerformanceSnapshot(PerfSnapshot* snapshot) {
    if (!snapshot) {
        return ErrorCode::INVALID_PARAMETER;
    }

    memset(snapshot, 0, sizeof(PerfSnapshot));

    // CPU使用率
    if (InitializePdh()) {
        PdhCollectQueryData(g_cpuQuery);
        PDH_FMT_COUNTERVALUE counterVal;
        if (PdhGetFormattedCounterValue(g_cpuTotal, PDH_FMT_DOUBLE, NULL, &counterVal) == ERROR_SUCCESS) {
            snapshot->cpuUsage = static_cast<float>(counterVal.doubleValue);
        }
    }

    // 内存使用率
    MEMORYSTATUSEX memStatus = { sizeof(memStatus) };
    if (GlobalMemoryStatusEx(&memStatus)) {
        snapshot->memoryUsage = static_cast<float>(memStatus.dwMemoryLoad);
        snapshot->availableMemoryMB = static_cast<long>(memStatus.ullAvailPhys / (1024 * 1024));
    }

    return ErrorCode::SUCCESS;
}

int GetCpuUsage(float* usagePercent, int coreCount) {
    if (!usagePercent || coreCount <= 0) {
        return ErrorCode::INVALID_PARAMETER;
    }

    // 简化实现：返回总体CPU使用率
    PerfSnapshot snapshot;
    GetPerformanceSnapshot(&snapshot);
    
    for (int i = 0; i < coreCount; i++) {
        usagePercent[i] = snapshot.cpuUsage;
    }

    return ErrorCode::SUCCESS;
}
