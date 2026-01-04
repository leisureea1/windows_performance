#include "../Exports/OptimizerExports.h"
#include "../CoreCommon/Logger.h"
#include "../CoreCommon/ErrorCode.h"
#include <vector>
#include <string>
#include <filesystem>
#include <ShlObj.h>

namespace fs = std::filesystem;

static std::vector<std::wstring> g_scannedFiles;

int ScanForJunkFiles(wchar_t*** outPathArray, int* outCount) {
    if (!outPathArray || !outCount) {
        return ErrorCode::INVALID_PARAMETER;
    }

    g_scannedFiles.clear();

    try {
        // 获取临时文件夹路径
        wchar_t tempPath[MAX_PATH];
        GetTempPathW(MAX_PATH, tempPath);

        std::vector<std::wstring> scanPaths = {
            tempPath,
        };

        // 添加 Windows Temp
        wchar_t winDir[MAX_PATH];
        GetWindowsDirectoryW(winDir, MAX_PATH);
        scanPaths.push_back(std::wstring(winDir) + L"\\Temp");

        // 添加用户 LocalAppData Temp
        wchar_t localAppData[MAX_PATH];
        if (SUCCEEDED(SHGetFolderPathW(NULL, CSIDL_LOCAL_APPDATA, NULL, 0, localAppData))) {
            scanPaths.push_back(std::wstring(localAppData) + L"\\Temp");
        }

        for (const auto& basePath : scanPaths) {
            if (!fs::exists(basePath)) continue;

            try {
                for (const auto& entry : fs::recursive_directory_iterator(basePath, 
                    fs::directory_options::skip_permission_denied)) {
                    if (entry.is_regular_file()) {
                        g_scannedFiles.push_back(entry.path().wstring());
                    }
                }
            }
            catch (...) {
                // 跳过无法访问的目录
            }
        }

        // 分配返回数组
        *outCount = static_cast<int>(g_scannedFiles.size());
        if (*outCount == 0) {
            *outPathArray = nullptr;
            return ErrorCode::SUCCESS;
        }

        *outPathArray = new wchar_t*[*outCount];
        for (int i = 0; i < *outCount; i++) {
            size_t len = g_scannedFiles[i].length() + 1;
            (*outPathArray)[i] = new wchar_t[len];
            wcscpy_s((*outPathArray)[i], len, g_scannedFiles[i].c_str());
        }

        LOG(L"Scanned " + std::to_wstring(*outCount) + L" junk files");
        return ErrorCode::SUCCESS;
    }
    catch (const std::exception& e) {
        LOG_ERROR(L"ScanForJunkFiles failed");
        return ErrorCode::OPERATION_FAILED;
    }
}

int CleanJunkFiles(const wchar_t* pathArray[], int count, int createBackup) {
    if (!pathArray || count <= 0) {
        return -1;
    }

    int deletedCount = 0;

    for (int i = 0; i < count; i++) {
        try {
            if (fs::exists(pathArray[i])) {
                if (createBackup) {
                    // 移动到回收站
                    SHFILEOPSTRUCTW fileOp = { 0 };
                    std::wstring path = pathArray[i];
                    path += L'\0'; // 双空终止符
                    fileOp.wFunc = FO_DELETE;
                    fileOp.pFrom = path.c_str();
                    fileOp.fFlags = FOF_ALLOWUNDO | FOF_NOCONFIRMATION | FOF_SILENT;
                    
                    if (SHFileOperationW(&fileOp) == 0) {
                        deletedCount++;
                    }
                }
                else {
                    if (fs::remove(pathArray[i])) {
                        deletedCount++;
                    }
                }
            }
        }
        catch (...) {
            // 跳过无法删除的文件
        }
    }

    LOG(L"Cleaned " + std::to_wstring(deletedCount) + L" files");
    return deletedCount;
}

void FreeScanResult(wchar_t** pathArray, int count) {
    if (pathArray) {
        for (int i = 0; i < count; i++) {
            delete[] pathArray[i];
        }
        delete[] pathArray;
    }
}
