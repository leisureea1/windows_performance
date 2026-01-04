#pragma once
#include <string>
#include <fstream>
#include <mutex>

class Logger {
public:
    static Logger& Instance();
    
    void Log(const std::wstring& message);
    void LogError(const std::wstring& message);
    void SetLastError(const std::wstring& error);
    std::wstring GetLastError() const;

private:
    Logger();
    ~Logger();
    
    std::wofstream m_logFile;
    std::wstring m_lastError;
    mutable std::mutex m_mutex;
};

#define LOG(msg) Logger::Instance().Log(msg)
#define LOG_ERROR(msg) Logger::Instance().LogError(msg)
