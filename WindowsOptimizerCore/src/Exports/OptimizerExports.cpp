#include "OptimizerExports.h"
#include "../CoreCommon/Logger.h"
#include "../CoreCommon/ErrorCode.h"

// 错误处理导出函数
int GetLastCoreError(wchar_t* buffer, int bufferSize) {
    if (!buffer || bufferSize <= 0) {
        return ErrorCode::INVALID_PARAMETER;
    }

    std::wstring lastError = Logger::Instance().GetLastError();
    if (lastError.empty()) {
        buffer[0] = L'\0';
        return ErrorCode::SUCCESS;
    }

    wcsncpy_s(buffer, bufferSize, lastError.c_str(), _TRUNCATE);
    return ErrorCode::SUCCESS;
}

// DLL入口点
BOOL APIENTRY DllMain(HMODULE hModule, DWORD ul_reason_for_call, LPVOID lpReserved) {
    switch (ul_reason_for_call) {
    case DLL_PROCESS_ATTACH:
        LOG(L"WindowsOptimizerCore DLL loaded");
        break;
    case DLL_PROCESS_DETACH:
        LOG(L"WindowsOptimizerCore DLL unloaded");
        break;
    }
    return TRUE;
}
