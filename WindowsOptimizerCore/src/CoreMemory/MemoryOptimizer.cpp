#include "../Exports/OptimizerExports.h"
#include "../CoreCommon/Logger.h"
#include "../CoreCommon/ErrorCode.h"
#include <Psapi.h>
#include <TlHelp32.h>

#pragma comment(lib, "psapi.lib")

int OptimizeMemory() {
    LOG(L"Starting memory optimization");

    // 清理当前进程的工作集
    EmptyWorkingSet(GetCurrentProcess());

    // 遍历所有进程，尝试清理工作集
    HANDLE hSnapshot = CreateToolhelp32Snapshot(TH32CS_SNAPPROCESS, 0);
    if (hSnapshot == INVALID_HANDLE_VALUE) {
        return ErrorCode::OPERATION_FAILED;
    }

    PROCESSENTRY32W pe32 = { sizeof(pe32) };
    int optimizedCount = 0;

    if (Process32FirstW(hSnapshot, &pe32)) {
        do {
            // 跳过系统关键进程
            if (pe32.th32ProcessID == 0 || pe32.th32ProcessID == 4) {
                continue;
            }

            HANDLE hProcess = OpenProcess(PROCESS_SET_QUOTA | PROCESS_QUERY_INFORMATION, 
                FALSE, pe32.th32ProcessID);
            if (hProcess) {
                if (EmptyWorkingSet(hProcess)) {
                    optimizedCount++;
                }
                CloseHandle(hProcess);
            }
        } while (Process32NextW(hSnapshot, &pe32));
    }

    CloseHandle(hSnapshot);

    LOG(L"Memory optimization completed, optimized " + std::to_wstring(optimizedCount) + L" processes");
    return ErrorCode::SUCCESS;
}
