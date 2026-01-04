#include "Logger.h"
#include <chrono>
#include <iomanip>
#include <sstream>
#include <ShlObj.h>

Logger& Logger::Instance() {
    static Logger instance;
    return instance;
}

Logger::Logger() {
    wchar_t path[MAX_PATH];
    if (SUCCEEDED(SHGetFolderPathW(NULL, CSIDL_LOCAL_APPDATA, NULL, 0, path))) {
        std::wstring logPath = std::wstring(path) + L"\\WindowsOptimizer\\core.log";
        m_logFile.open(logPath, std::ios::app);
    }
}

Logger::~Logger() {
    if (m_logFile.is_open()) {
        m_logFile.close();
    }
}

void Logger::Log(const std::wstring& message) {
    std::lock_guard<std::mutex> lock(m_mutex);
    if (m_logFile.is_open()) {
        auto now = std::chrono::system_clock::now();
        auto time = std::chrono::system_clock::to_time_t(now);
        std::tm tm;
        localtime_s(&tm, &time);
        
        m_logFile << L"[" << std::put_time(&tm, L"%Y-%m-%d %H:%M:%S") << L"] INFO: " << message << std::endl;
    }
}

void Logger::LogError(const std::wstring& message) {
    std::lock_guard<std::mutex> lock(m_mutex);
    m_lastError = message;
    if (m_logFile.is_open()) {
        auto now = std::chrono::system_clock::now();
        auto time = std::chrono::system_clock::to_time_t(now);
        std::tm tm;
        localtime_s(&tm, &time);
        
        m_logFile << L"[" << std::put_time(&tm, L"%Y-%m-%d %H:%M:%S") << L"] ERROR: " << message << std::endl;
    }
}

void Logger::SetLastError(const std::wstring& error) {
    std::lock_guard<std::mutex> lock(m_mutex);
    m_lastError = error;
}

std::wstring Logger::GetLastError() const {
    std::lock_guard<std::mutex> lock(m_mutex);
    return m_lastError;
}
