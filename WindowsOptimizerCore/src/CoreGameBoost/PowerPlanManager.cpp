#include "../Exports/OptimizerExports.h"
#include "../CoreCommon/Logger.h"
#include "../CoreCommon/ErrorCode.h"
#include <powrprof.h>

#pragma comment(lib, "PowrProf.lib")

// 电源计划 GUID
static const GUID GUID_HIGH_PERFORMANCE = { 0x8c5e7fda, 0xe8bf, 0x4a96, { 0x9a, 0x85, 0xa6, 0xe2, 0x3a, 0x8c, 0x63, 0x5c } };
static const GUID GUID_BALANCED = { 0x381b4222, 0xf694, 0x41f0, { 0x96, 0x85, 0xff, 0x5b, 0xb2, 0x60, 0xdf, 0x2e } };

static GUID g_previousPowerPlan = GUID_BALANCED;
static bool g_gameModeEnabled = false;

int EnableGameMode(int targetProcessId) {
    // 保存当前电源计划
    GUID* pActiveGuid = NULL;
    if (PowerGetActiveScheme(NULL, &pActiveGuid) == ERROR_SUCCESS) {
        g_previousPowerPlan = *pActiveGuid;
        LocalFree(pActiveGuid);
    }

    // 切换到高性能电源计划
    DWORD result = PowerSetActiveScheme(NULL, &GUID_HIGH_PERFORMANCE);
    if (result != ERROR_SUCCESS) {
        LOG_ERROR(L"Failed to set high performance power plan");
        return ErrorCode::OPERATION_FAILED;
    }

    // 如果指定了进程，提升其优先级
    if (targetProcessId > 0) {
        HANDLE hProcess = OpenProcess(PROCESS_SET_INFORMATION, FALSE, targetProcessId);
        if (hProcess) {
            SetPriorityClass(hProcess, HIGH_PRIORITY_CLASS);
            CloseHandle(hProcess);
        }
    }

    g_gameModeEnabled = true;
    LOG(L"Game mode enabled");
    return ErrorCode::SUCCESS;
}

int DisableGameMode() {
    if (!g_gameModeEnabled) {
        return ErrorCode::SUCCESS;
    }

    // 恢复之前的电源计划
    DWORD result = PowerSetActiveScheme(NULL, &g_previousPowerPlan);
    if (result != ERROR_SUCCESS) {
        LOG_ERROR(L"Failed to restore power plan");
        return ErrorCode::OPERATION_FAILED;
    }

    g_gameModeEnabled = false;
    LOG(L"Game mode disabled");
    return ErrorCode::SUCCESS;
}

float GetCurrentFPS() {
    // FPS监控需要更复杂的实现（如DXGI hook）
    // 这里返回占位值
    return 0.0f;
}
