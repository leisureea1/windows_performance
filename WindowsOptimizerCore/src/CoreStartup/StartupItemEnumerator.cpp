#include "../Exports/OptimizerExports.h"
#include "../CoreCommon/Logger.h"
#include "../CoreCommon/ErrorCode.h"
#include <vector>
#include <string>
#include <ShlObj.h>

static std::vector<StartupItem> g_startupItems;

static void EnumerateRegistryStartupItems(HKEY hRootKey, const wchar_t* subKey, int location) {
    HKEY hKey;
    if (RegOpenKeyExW(hRootKey, subKey, 0, KEY_READ, &hKey) != ERROR_SUCCESS) {
        return;
    }

    wchar_t valueName[256];
    wchar_t valueData[512];
    DWORD valueNameSize, valueDataSize, valueType;
    DWORD index = 0;

    while (true) {
        valueNameSize = 256;
        valueDataSize = sizeof(valueData);

        LONG result = RegEnumValueW(hKey, index++, valueName, &valueNameSize, 
            NULL, &valueType, (LPBYTE)valueData, &valueDataSize);

        if (result != ERROR_SUCCESS) {
            break;
        }

        if (valueType == REG_SZ || valueType == REG_EXPAND_SZ) {
            StartupItem item = { 0 };
            
            // 生成唯一ID
            swprintf_s(item.id, L"%s\\%s\\%s", 
                hRootKey == HKEY_CURRENT_USER ? L"HKCU" : L"HKLM",
                subKey, valueName);
            
            wcsncpy_s(item.name, valueName, 255);
            wcsncpy_s(item.path, valueData, 511);
            item.location = location;
            item.isEnabled = 1;

            g_startupItems.push_back(item);
        }
    }

    RegCloseKey(hKey);
}

static void EnumerateStartupFolder() {
    wchar_t startupPath[MAX_PATH];
    if (FAILED(SHGetFolderPathW(NULL, CSIDL_STARTUP, NULL, 0, startupPath))) {
        return;
    }

    WIN32_FIND_DATAW findData;
    std::wstring searchPath = std::wstring(startupPath) + L"\\*.lnk";
    
    HANDLE hFind = FindFirstFileW(searchPath.c_str(), &findData);
    if (hFind == INVALID_HANDLE_VALUE) {
        return;
    }

    do {
        if (!(findData.dwFileAttributes & FILE_ATTRIBUTE_DIRECTORY)) {
            StartupItem item = { 0 };
            
            std::wstring fullPath = std::wstring(startupPath) + L"\\" + findData.cFileName;
            wcsncpy_s(item.id, fullPath.c_str(), 255);
            
            // 移除 .lnk 扩展名作为名称
            std::wstring name = findData.cFileName;
            size_t dotPos = name.rfind(L'.');
            if (dotPos != std::wstring::npos) {
                name = name.substr(0, dotPos);
            }
            wcsncpy_s(item.name, name.c_str(), 255);
            wcsncpy_s(item.path, fullPath.c_str(), 511);
            item.location = 2; // StartupFolder
            item.isEnabled = 1;

            g_startupItems.push_back(item);
        }
    } while (FindNextFileW(hFind, &findData));

    FindClose(hFind);
}

int EnumerateStartupItems(StartupItem* buffer, int* bufferSize) {
    if (!bufferSize) {
        return ErrorCode::INVALID_PARAMETER;
    }

    // 重新扫描
    g_startupItems.clear();

    // 注册表启动项 - HKCU
    EnumerateRegistryStartupItems(HKEY_CURRENT_USER, 
        L"SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\Run", 0);

    // 注册表启动项 - HKLM
    EnumerateRegistryStartupItems(HKEY_LOCAL_MACHINE, 
        L"SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\Run", 1);

    // 启动文件夹
    EnumerateStartupFolder();

    int itemCount = static_cast<int>(g_startupItems.size());

    // 如果buffer为空，只返回需要的大小
    if (!buffer) {
        *bufferSize = itemCount;
        return ErrorCode::SUCCESS;
    }

    // 检查缓冲区大小
    if (*bufferSize < itemCount) {
        *bufferSize = itemCount;
        return ErrorCode::BUFFER_TOO_SMALL;
    }

    // 复制数据
    for (int i = 0; i < itemCount; i++) {
        buffer[i] = g_startupItems[i];
    }
    *bufferSize = itemCount;

    LOG(L"Enumerated " + std::to_wstring(itemCount) + L" startup items");
    return ErrorCode::SUCCESS;
}

int ToggleStartupItem(const wchar_t* itemId, int enable) {
    if (!itemId) {
        return ErrorCode::INVALID_PARAMETER;
    }

    std::wstring id(itemId);

    // 检查是否是启动文件夹项
    if (id.find(L"\\Startup\\") != std::wstring::npos || id.find(L".lnk") != std::wstring::npos) {
        // 通过重命名来禁用/启用
        std::wstring newPath = id;
        if (enable) {
            // 移除 .disabled 后缀
            size_t pos = newPath.rfind(L".disabled");
            if (pos != std::wstring::npos) {
                newPath = newPath.substr(0, pos);
            }
        }
        else {
            // 添加 .disabled 后缀
            if (newPath.find(L".disabled") == std::wstring::npos) {
                newPath += L".disabled";
            }
        }

        if (MoveFileW(id.c_str(), newPath.c_str())) {
            return ErrorCode::SUCCESS;
        }
        return ErrorCode::OPERATION_FAILED;
    }

    // 注册表项 - 使用 StartupApproved 键
    HKEY hRootKey = (id.find(L"HKCU") != std::wstring::npos) ? HKEY_CURRENT_USER : HKEY_LOCAL_MACHINE;
    
    HKEY hKey;
    const wchar_t* approvedPath = L"SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\Explorer\\StartupApproved\\Run";
    
    if (RegCreateKeyExW(hRootKey, approvedPath, 0, NULL, 0, KEY_WRITE, NULL, &hKey, NULL) != ERROR_SUCCESS) {
        return ErrorCode::REGISTRY_ERROR;
    }

    // 提取值名称
    size_t lastSlash = id.rfind(L'\\');
    std::wstring valueName = (lastSlash != std::wstring::npos) ? id.substr(lastSlash + 1) : id;

    // 设置启用/禁用状态
    BYTE data[12] = { 0 };
    data[0] = enable ? 0x02 : 0x03;

    LONG result = RegSetValueExW(hKey, valueName.c_str(), 0, REG_BINARY, data, sizeof(data));
    RegCloseKey(hKey);

    return (result == ERROR_SUCCESS) ? ErrorCode::SUCCESS : ErrorCode::REGISTRY_ERROR;
}
