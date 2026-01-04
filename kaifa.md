# 1. 项目概述
本项目是一个面向Windows平台的桌面应用，旨在通过自动化、定制化的系统调整与清理操作，提升计算机的整体运行效能，并为游戏应用场景提供针对性的性能优化。该工具将用户从繁琐的手动系统优化中解放，提供一键式的优化方案和详细的硬件监控。主要目标用户为PC游戏玩家及对系统性能有较高要求的普通用户，适用于个人电脑的日常维护与游戏前的快速优化。

# 2. 核心功能需求分析
### 系统清理模块
*   P0：扫描并删除系统临时文件夹、用户临时文件夹、Windows更新缓存中的文件。
*   P0：扫描并清理常见浏览器（Chrome, Firefox, Edge）的缓存、Cookie、历史记录数据。
*   P1：扫描并删除通过控制面板“卸载程序”后残留的空文件夹和零散文件。
*   P2：扫描并清理注册表中已知的无效软件路径、已卸载软件的残留项和冗余的全局唯一标识符。

### 内存优化模块
*   P0：提供一个按钮，触发对系统工作集的整理，并尝试清空系统文件缓存。
*   P0：在系统托盘或主界面实时显示当前物理内存和虚拟内存的使用率。
*   P1：在物理内存使用率超过85%时，向用户弹出通知提醒。
*   P2：提供一个选项，允许用户一键将当前运行的、可识别的非系统关键后台进程挂起。

### 游戏加速模块
*   P0：提供一个“游戏模式”开关。开启后，自动将当前用户活动的电源计划切换至“高性能”。
*   P0：在“游戏模式”下，自动将用户指定的游戏进程（或前台进程）的CPU优先级设置为“高”。
*   P1：提供一个浮窗，在游戏运行时显示实时帧率、CPU占用率和内存占用率。
*   P2：允许用户配置一个进程名单，“游戏模式”开启后自动终止名单内的进程。

### 启动优化模块
*   P0：列出所有通过注册表和启动文件夹配置的启动项，并允许用户禁用或启用。
*   P0：列出所有非Microsoft核心的、启动类型为“自动”的系统服务，并允许用户将其修改为“手动”。
*   P1：记录并展示本次开机自用户登录到桌面可操作所花费的时间。
*   P2：提供一个向导，引导用户根据硬件配置（如是否SSD）调整系统服务的启动延迟。

### 硬件性能模块
*   P0：在仪表盘界面实时显示CPU各个核心的使用率、频率和封装温度。
*   P0：检测NVIDIA/AMD显卡的当前驱动版本，并与官方提供的版本进行比对，提示更新。
*   P1：对机械硬盘（HDD）进行碎片分析，并提供碎片整理的建议和执行功能。
*   P2：提供不同电源计划（平衡、高性能、节能）的一键切换按钮。

### 网络优化模块
*   P1：提供一个功能，通过向一组公共测速点发送ICMP包，测试并显示当前网络延迟。
*   P2：提供一个功能，从预置的公共DNS服务器列表中（如`1.1.1.1`, `8.8.8.8`）选择一组进行快速切换。
*   P2：提供一个功能，调整当前网络适配器的“连接优先级”，以优先使用有线网络或指定Wi-Fi。

# 3. 技术架构设计
```
+--------------------------------------------+
|               展示层 (C# WPF)              |
|  +----------------+  +------------------+  |
|  | 主窗口/仪表盘  |  | 各功能模块控件  |  |
|  +----------------+  +------------------+  |
+-------------------|----------------|-------+
                    | P/Invoke       | COM/Interop
                    v                v
+--------------------------------------------+
|            核心业务层 (C++)                |
|  +---------+ +---------+ +---------+       |
|  | 清理模块 | | 加速模块 | | 监控模块 | ... |
|  +---------+ +---------+ +---------+       |
|              WinAPI / WMI / NTAPI          |
+-------------------|------------------------+
                    | SQLite C Interface
                    v
+--------------------------------------------+
|              数据持久层                    |
|              SQLite数据库                  |
| (存储配置、历史记录、用户自定义规则)       |
+--------------------------------------------+
```

**架构说明**：
*   **展示层**：采用C# WPF实现。负责所有用户交互，界面渲染，以及调用C++核心层提供的功能。设计遵循MVVM模式以实现关注点分离。
*   **核心业务层**：采用C++实现。负责所有与Windows系统底层交互的高性能、高风险操作，如文件操作、注册表修改、进程管理、硬件信息查询。该层编译为动态链接库，通过P/Invoke方式供WPF层调用。
*   **数据持久层**：采用嵌入式数据库SQLite。用于存储应用程序配置、用户优化方案、操作历史记录等结构化数据。因其无需独立服务、部署简单、性能足够，适合桌面应用。
*   **数据流向**：
    1.  用户在WPF界面触发操作（如点击“清理垃圾”）。
    2.  WPF ViewModel通过P/Invoke调用C++ DLL中的对应导出函数。
    3.  C++模块调用WinAPI、WMI等完成实际系统操作，并返回结果。
    4.  WPF接收结果，更新界面状态，并可选地将操作日志通过C++层或直接使用System.Data.SQLite写入本地SQLite数据库。
    5.  启动时，WPF从数据库读取用户配置和历史数据，初始化界面。

# 4. 项目目录结构设计
### WPF前端项目目录 (WindowsOptimizerWPF)
```
WindowsOptimizerWPF/
├── App.xaml/App.xaml.cs                     # 应用程序入口和全局资源
├── MainWindow.xaml/MainWindow.xaml.cs       # 主窗口（仪表盘视图）
├── Views/                                   # 其他功能视图
│   ├── CleanupView.xaml/.cs
│   ├── GameBoostView.xaml/.cs
│   ├── StartupView.xaml/.cs
│   ├── HardwareView.xaml/.cs
│   ├── NetworkView.xaml/.cs
│   └── MemoryView.xaml/.cs
├── ViewModels/                              # ViewModel层
│   ├── MainWindowViewModel.cs
│   ├── CleanupViewModel.cs
│   ├── GameBoostViewModel.cs
│   ├── ...
│   └── ViewModelBase.cs                     # ViewModel基类，实现INotifyPropertyChanged
├── Models/                                  # 数据模型
│   ├── ProcessInfo.cs
│   ├── StartupItem.cs
│   ├── HardwareSnapshot.cs
│   └── ...
├── Services/                                # 服务层（封装对Core的调用和业务逻辑）
│   ├── Interfaces/                          # 服务接口
│   │   ├── ICleanupService.cs
│   │   ├── IGameBoostService.cs
│   │   └── ...
│   ├── CoreWrapper/                         # P/Invoke调用封装
│   │   ├── NativeMethods.cs                 # DllImport声明
│   │   ├── CoreCleanupService.cs            # 实现ICleanupService，调用C++ DLL
│   │   └── ...
│   └── LocalDataService.cs                  # 封装SQLite数据库操作
├── Styles/                                  # 全局样式和控件模板
│   ├── Colors.xaml                          # 颜色资源
│   ├── Fonts.xaml                           # 字体资源
│   ├── ButtonStyles.xaml                    # 按钮样式
│   ├── CardStyles.xaml                      # 信息卡片样式
│   └── Themes/
│       └── Generic.xaml                     # 自定义控件默认样式
├── Assets/                                  # 静态资源（图片、图标等）
├── Utils/                                   # 通用工具类
│   ├── RelayCommand.cs                      # ICommand实现
│   └── MessageBoxHelper.cs
└── App.config
```

### C++核心层项目目录 (WindowsOptimizerCore)
```
WindowsOptimizerCore/
├── src/
│   ├── CoreCleanup/                         # 系统清理模块
│   │   ├── FileCleaner.h/.cpp               # 文件清理
│   │   ├── RegistryCleaner.h/.cpp           # 注册表清理
│   │   └── BrowserDataCleaner.h/.cpp        # 浏览器数据清理
│   ├── CoreGameBoost/                       # 游戏加速模块
│   │   ├── ProcessManager.h/.cpp            # 进程优先级管理
│   │   ├── PowerPlanManager.h/.cpp          # 电源计划管理
│   │   └── FPSMonitor.h/.cpp                # FPS监控
│   ├── CoreHardware/                        # 硬件监控模块
│   │   ├── CpuMonitor.h/.cpp                # CPU信息（WMI/PerfCounters）
│   │   ├── GpuMonitor.h/.cpp                # GPU信息（WMI/DXGI）
│   │   ├── DiskAnalyzer.h/.cpp              # 磁盘分析（WMI/碎片整理API）
│   │   └── TemperatureSensor.h/.cpp         # 温度读取（可能依赖第三方库如LibreHardwareMonitor）
│   ├── CoreStartup/                         # 启动优化模块
│   │   ├── StartupItemEnumerator.h/.cpp     # 枚举启动项（注册表、启动文件夹）
│   │   └── ServiceManager.h/.cpp            # 服务管理
│   ├── CoreMemory/                          # 内存优化模块
│   │   └── MemoryOptimizer.h/.cpp           # 内存整理API调用
│   ├── CoreCommon/                          # 公共基础
│   │   ├── Logger.h/.cpp                    # 日志系统
│   │   ├── ErrorCode.h                      # 统一错误码定义
│   │   └── SafeWinAPI.h                     # 安全调用WinAPI的包装
│   ├── DataAccess/                          # 数据访问（可选，也可由C#直接操作SQLite）
│   │   └── DatabaseHelper.h/.cpp            # 封装SQLite C接口操作
│   └── Exports/                             # DLL导出接口定义
│       ├── OptimizerExports.h               # 供C#调用的C风格函数声明
│       └── OptimizerExports.cpp             # 函数实现，调用各模块功能
├── include/                                 # 公共头文件目录（对外暴露）
│   └── WindowsOptimizerCore.h               # 主包含文件，包含所有导出函数声明
├── libs/                                    # 第三方库（如SQLite amalgamation）
│   └── sqlite3.h/.c
└── WindowsOptimizerCore.vcxproj             # Visual Studio项目文件
```

# 5. 核心模块设计说明
### 1. 系统清理模块
*   **模块职责**：负责扫描、识别并安全地删除系统中的冗余文件和数据。
*   **核心类/组件**：
    *   `FileCleaner`：执行临时文件、缓存文件、残留文件夹的扫描与删除。
    *   `RegistryCleaner`：执行注册表无效项的扫描与清理（需严格限定范围并备份）。
    *   `BrowserDataCleaner`：清理特定浏览器在磁盘上的数据存储。
*   **对外暴露接口**：
    *   `DLL_EXPORT int ScanForJunkFiles(wchar_t** resultList, int* count);`
    *   `DLL_EXPORT int CleanJunkFiles(const wchar_t* fileList[], int count, int backupFlag);`
*   **依赖模块**：CoreCommon（日志、错误处理）。

### 2. 游戏加速模块
*   **模块职责**：管理与游戏性能相关的系统设置和进程状态。
*   **核心类/组件**：
    *   `PowerPlanManager`：读取和切换系统电源计划。
    *   `ProcessManager`：查询进程列表、调整进程优先级、终止进程。
    *   `FPSMonitor`：通过DXGI接口或与游戏内叠加程序（如RTSS）通信获取帧率。
*   **对外暴露接口**：
    *   `DLL_EXPORT int EnableGameMode(int gamePid);`
    *   `DLL_EXPORT int DisableGameMode();`
    *   `DLL_EXPORT float GetCurrentFPS();`
*   **依赖模块**：CoreCommon。

### 3. 硬件监控模块
*   **模块职责**：采集并封装CPU、GPU、磁盘等硬件传感器的实时数据。
*   **核心类/组件**：
    *   `CpuMonitor`：通过Performance Counters或WMI查询CPU负载、频率、温度。
    *   `GpuMonitor`：通过WMI或DXGI查询GPU负载、显存、温度及驱动信息。
    *   `DiskAnalyzer`：使用`Defrag`相关API分析磁盘碎片。
*   **对外暴露接口**：
    *   `DLL_EXPORT int GetCpuUsage(float* usagePercent, int coreCount);`
    *   `DLL_EXPORT int GetGpuInfo(GpuInfoStruct* info);`
    *   `DLL_EXPORT int AnalyzeDiskFragmentation(const wchar_t* driveLetter, FragmentationReport* report);`
*   **依赖模块**：CoreCommon。可能依赖第三方硬件库。

### 4. 启动优化模块
*   **模块职责**：枚举和管理影响系统启动速度的项。
*   **核心类/组件**：
    *   `StartupItemEnumerator`：从注册表（`HKCU\Software\Microsoft\Windows\CurrentVersion\Run`等）和启动文件夹收集启动项。
    *   `ServiceManager`：枚举系统服务，并提供启用/禁用/修改启动类型的有限操作。
*   **对外暴露接口**：
    *   `DLL_EXPORT int EnumerateStartupItems(StartupItem* items, int* itemCount);`
    *   `DLL_EXPORT int ToggleStartupItem(const wchar_t* itemId, int enable);`
*   **依赖模块**：CoreCommon。

### 5. 核心通信与数据模块
*   **模块职责**：为C# WPF前端提供调用C++功能的桥梁，并管理应用配置数据。
*   **核心类/组件**：
    *   `NativeMethods`（C#）：包含所有DLLImport声明的静态类。
    *   `CoreCleanupService`（C#）：实现`ICleanupService`，封装对`FileCleaner`等C++函数的调用，处理数据转换和异常。
    *   `LocalDataService`（C#）：使用`System.Data.SQLite`管理数据库连接和执行CRUD操作。
*   **对外暴露接口**：各C#服务类实现的接口（如`ICleanupService.ScanAsync()`）。
*   **依赖模块**：所有C++核心功能模块、SQLite数据库。

# 6. API 接口设计
以下是C++核心层DLL暴露给C#层的C风格函数接口示例。
```
### int GetSystemInfo(SystemInfo* outInfo)
**描述**：获取系统基本信息，用于仪表盘展示。
**请求参数**：`outInfo` (输出参数)，指向`SystemInfo`结构体的指针。
**响应结构**：
- 成功：返回0，`outInfo`结构体被填充。
- 失败：返回非0错误码，可通过`GetLastCoreError()`获取错误信息。

**SystemInfo 结构体**：
typedef struct {
    wchar_t osVersion[128];
    unsigned long long totalPhysicalMemory; // Bytes
    unsigned long long totalDiskSpace;      // Bytes
    wchar_t cpuName[64];
    int     cpuCoreCount;
} SystemInfo;
```

```
### int ScanForJunkFiles(wchar_t** outPathArray, int* outCount)
**描述**：扫描系统垃圾文件，返回找到的文件路径列表。
**请求参数**：
- `outPathArray` (输出参数)：指向`wchar_t*`数组的指针的指针，用于接收路径列表。调用方负责使用`FreeScanResult`释放内存。
- `outCount` (输出参数)：指向整数的指针，用于接收找到的文件数量。
**响应**：成功返回0，失败返回错误码。
```

```
### int CleanJunkFiles(const wchar_t* pathArray[], int count, int createBackup)
**描述**：删除指定的文件列表。
**请求参数**：
- `pathArray`：要删除的文件路径数组。
- `count`：数组长度。
- `createBackup`：非0表示在删除前将文件移动到回收站或备份目录；0表示直接删除。
**响应**：返回成功删除的文件数量，失败返回-1。
```

```
### int EnableGameMode(int targetProcessId)
**描述**：启用游戏模式，调整系统设置。
**请求参数**：
- `targetProcessId`：游戏进程的PID。如果为0，则以后台优化为主（如切换电源计划）。
**响应**：成功返回0，失败返回错误码。
```

```
### int DisableGameMode()
**描述**：禁用游戏模式，恢复系统设置。
**请求参数**：无。
**响应**：成功返回0，失败返回错误码。
```

```
### int GetPerformanceSnapshot(PerfSnapshot* snapshot)
**描述**：获取当前的系统性能快照（CPU、内存、GPU使用率）。
**请求参数**：`snapshot` (输出参数)，指向`PerfSnapshot`结构体的指针。
**PerfSnapshot 结构体**：
typedef struct {
    float cpuUsage;     // 百分比
    float memoryUsage;  // 物理内存使用百分比
    float gpuUsage;     // 百分比
    long  availableMemory; // 可用物理内存 (MB)
} PerfSnapshot;
```

```
### int EnumerateStartupItems(StartupItem* buffer, int* bufferSize)
**描述**：枚举所有启动项。
**请求参数**：
- `buffer`：指向`StartupItem`数组的指针，用于接收数据。如果为NULL，则`bufferSize`返回所需缓冲区大小（以项为单位）。
- `bufferSize`：输入时为缓冲区容量，输出时为实际写入/需要的项数。
**响应**：成功返回0，缓冲区不足返回特定错误码。
```

```
### int ToggleStartupItem(const wchar_t* registryKeyOrFilePath, int enable)
**描述**：启用或禁用一个启动项。
**请求参数**：
- `registryKeyOrFilePath`：启动项的注册表键名或快捷方式路径。
- `enable`：1表示启用，0表示禁用。
**响应**：成功返回0，失败返回错误码。
```

# 7. 数据结构与模型设计
### 核心实体/结构
1.  **UserConfig (用户配置表)**
    *   `Id` INTEGER PRIMARY KEY
    *   `Key` TEXT UNIQUE NOT NULL (e.g., “GameMode.AutoSwitch“, “Cleanup.BackupBeforeDelete“)
    *   `Value` TEXT
    *   `DataType` INTEGER (0: String, 1: Int, 2: Bool)

2.  **OptimizationProfile (优化方案表)**
    *   `Id` INTEGER PRIMARY KEY
    *   `Name` TEXT NOT NULL (e.g., “深度清理”, “游戏竞技”)
    *   `Description` TEXT
    *   `IsSystemDefault` BOOLEAN DEFAULT 0
    *   *关系*：与`OptimizationAction`为1:N。

3.  **OptimizationAction (优化动作表)**
    *   `Id` INTEGER PRIMARY KEY
    *   `ProfileId` INTEGER FOREIGN KEY REFERENCES OptimizationProfile(Id)
    *   `Module` TEXT NOT NULL (e.g., “Cleanup”, “GameBoost”)
    *   `Action` TEXT NOT NULL (e.g., “DeleteTempFiles”, “SetHighPriority”)
    *   `Parameters` TEXT (JSON格式存储动作参数)
    *   `Order` INTEGER (执行顺序)

4.  **ScanHistory (扫描历史表)**
    *   `Id` INTEGER PRIMARY KEY
    *   `Timestamp` DATETIME DEFAULT CURRENT_TIMESTAMP
    *   `Module` TEXT
    *   `ItemsFound` INTEGER (扫描到的项目数量，如垃圾文件数)
    *   `Details` TEXT (可存储JSON格式的扫描摘要)

5.  **PerformanceSnapshot (性能快照表)**
    *   `Id` INTEGER PRIMARY KEY
    *   `Timestamp` DATETIME DEFAULT CURRENT_TIMESTAMP
    *   `CpuUsage` REAL
    *   `MemoryUsage` REAL
    *   `GpuUsage` REAL
    *   `AvailableMemoryMB` INTEGER
    *   `Notes` TEXT (可关联游戏名或活动标签)

### 建表SQL
```sql
-- 用户配置表
CREATE TABLE UserConfig (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    Key TEXT UNIQUE NOT NULL,
    Value TEXT,
    DataType INTEGER NOT NULL DEFAULT 0
);

-- 优化方案表
CREATE TABLE OptimizationProfile (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    Name TEXT NOT NULL,
    Description TEXT,
    IsSystemDefault BOOLEAN DEFAULT 0
);

-- 优化动作表
CREATE TABLE OptimizationAction (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    ProfileId INTEGER NOT NULL,
    Module TEXT NOT NULL,
    Action TEXT NOT NULL,
    Parameters TEXT,
    `Order` INTEGER DEFAULT 0,
    FOREIGN KEY (ProfileId) REFERENCES OptimizationProfile(Id) ON DELETE CASCADE
);

-- 扫描历史表
CREATE TABLE ScanHistory (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    Timestamp DATETIME DEFAULT CURRENT_TIMESTAMP,
    Module TEXT NOT NULL,
    ItemsFound INTEGER DEFAULT 0,
    Details TEXT
);

-- 性能快照表
CREATE TABLE PerformanceSnapshot (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    Timestamp DATETIME DEFAULT CURRENT_TIMESTAMP,
    CpuUsage REAL,
    MemoryUsage REAL,
    GpuUsage REAL,
    AvailableMemoryMB INTEGER,
    Notes TEXT
);
```

# 8. 开发流程与任务分解
### 第一阶段：框架搭建与基础模块 (预计 3 周)
*   **任务1**：创建解决方案，搭建WPF项目（MVVM基础框架）和C++ DLL项目。 (1天)
*   **任务2**：设计并实现核心公共模块（C++ `Logger`, `ErrorCode`, C# `ViewModelBase`, `RelayCommand`）。 (3天)
*   **任务3**：集成SQLite，设计数据库表结构，实现C# `LocalDataService`基础CRUD。 (2天)
*   **任务4**：实现P/Invoke通信框架（C++导出函数桩，C# `NativeMethods`封装）。 (2天)
*   **任务5**：实现主窗口UI框架，包含导航栏和内容区域。应用基础样式（Colors, Fonts）。 (3天)
*   **并行任务**：任务2、3、4可并行开发。

### 第二阶段：核心功能实现 (预计 5-6 周)
*   **任务6**：硬件监控模块（`CpuMonitor`, `GpuMonitor`），并在WPF仪表盘上实现实时图表显示。 (1.5周)
*   **任务7**：系统清理模块（`FileCleaner`，实现基础临时文件清理），并在WPF界面提供扫描和清理按钮。 (1周)
*   **任务8**：游戏加速模块（`PowerPlanManager`, `ProcessManager`），实现一键游戏模式开关。 (1周)
*   **任务9**：内存优化模块（`MemoryOptimizer`），实现内存释放功能。 (2天)
*   **任务10**：启动优化模块（`StartupItemEnumerator`），在WPF界面列表显示启动项并提供开关。 (1周)
*   **里程碑**：完成以上任务后，应用具备核心的监控、清理、加速、启动项管理功能。

### 第三阶段：功能完善与UI优化 (预计 3-4 周)
*   **任务11**：实现各模块更细化的功能（如浏览器清理、碎片整理、FPS监控、网络延迟测试）。 (2周)
*   **任务12**：开发“优化方案”功能，允许用户创建、保存、一键执行自定义优化组合。 (1周)
*   **任务13**：完善所有界面的UI/UX，统一控件样式，优化动画和交互反馈。 (1周)
*   **任务14**：实现设置页面，将所有可配置项（如清理白名单、游戏模式进程列表）与数据库绑定。 (3天)

### 第四阶段：测试与发布准备 (预计 2 周)
*   **任务15**：对C++模块进行全面的单元测试和边界测试，确保系统操作安全。 (1周)
*   **任务16**：进行集成测试和用户场景测试（模拟玩家完整流程）。 (3天)
*   **任务17**：打包部署（ClickOnce或MSI安装包），准备发布文档。 (2天)

# 9. 风险点与注意事项
### 性能风险及应对
*   **风险**：实时硬件监控（尤其是温度）轮询频率过高，造成额外CPU占用。
*   **应对**：监控数据的采样间隔设置为可配置（如默认1秒），并在应用失去焦点时降低频率或暂停。
*   **风险**：大规模文件扫描（如全盘查找垃圾文件）导致界面卡顿。
*   **应对**：所有耗时操作必须在后台线程进行，通过进度回调更新UI。提供“停止”按钮。

### 安全风险及防护
*   **风险**：误删用户重要文件或破坏系统关键注册表项。
*   **应对**：
    1.  所有删除操作（尤其是注册表）前必须提供备份选项，并在执行前明确告知用户风险。
    2.  严格限定扫描范围，使用已知的安全路径和模式匹配，避免深度遍历系统目录。
    3.  对注册表清理，只针对公认的“已知无效项”列表进行操作，禁止模糊匹配删除。
*   **风险**：提权漏洞。部分操作（如修改系统服务）可能需要管理员权限。
*   **应对**：应用清单文件（`app.manifest`）中设置`requestedExecutionLevel`为`requireAdministrator`，确保所有操作在一致的高权限下运行，避免部分失败。

### 技术选型风险
*   **风险**：C++与C#互操作（P/Invoke）复杂度高，易引发内存泄漏和访问违规。
*   **应对**：
    1.  明确定义数据所有权。由C++分配的内存，必须提供明确的C++导出函数（如`FreeBuffer`）供C#调用释放。
    2.  使用固定的、简单的数据类型（如`int`, `wchar_t*`）作为接口参数，避免传递复杂C++对象。
    3.  在C#侧使用`SafeHandle`或`finally`块确保资源释放。

### 新手容易踩坑的地方
1.  **注册表操作**：在64位系统上，要注意`Wow64`重定向。访问`HKEY_LOCAL_MACHINE\Software`时，应使用`KEY_WOW64_64KEY`标志确保访问的是64位视图。
2.  **进程权限**：调整系统进程或高权限进程的优先级/状态可能会失败。代码中必须处理`Access Denied`错误，并优雅降级。
3.  **WMI查询性能**：频繁创建和释放`WMI`连接开销大。对于需要持续监控的数据，应复用单个连接和查询器。
4.  **UI线程阻塞**：在WPF中，从C++回调更新UI控件时，必须通过`Dispatcher.Invoke`切换到UI线程，否则会引发异常。
5.  **资源泄漏**：C++中手动分配的内存、打开的句柄（`HANDLE`）、`WMI`枚举器（`IEnumWbemClassObject`）等必须确保在每条执行路径上都被正确释放。使用RAII（资源获取即初始化）范式是最佳实践。

### 需要特别注意的边界情况
1.  **多用户环境**：清理临时文件时，需考虑当前用户是否有权限访问其他用户的目录（通常没有，且不应访问）。
2.  **游戏检测**：识别“游戏进程”可能不可靠。优先采用用户手动指定进程列表的方式，辅助以前台进程检测。
3.  **驱动程序更新**：检测到显卡驱动有更新时，**绝不能**尝试自动下载和安装。应只提供跳转到官方网站下载页面的链接和提示信息。
4.  **固态硬盘（SSD）**：在检测到系统盘为SSD时，应自动禁用并隐藏“磁盘碎片整理”相关功能，因为对SSD进行碎片整理无益且有害。
5.  **后台进程管理**：终止进程是危险操作。必须提供明确的进程列表，并排除关键系统进程（如`csrss.exe`, `explorer.exe`）。建议提供一个“恢复”功能，允许用户重启被误关的进程。