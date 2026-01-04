# Windows 系统优化器

一个面向 Windows 平台的桌面应用，提供系统清理、内存优化、游戏加速、启动管理和硬件监控功能。

## 项目结构

```
WindowsOptimizer/
├── WindowsOptimizer.sln          # Visual Studio 解决方案
├── WindowsOptimizerWPF/          # C# WPF 前端项目
│   ├── Views/                    # 视图层
│   ├── ViewModels/               # ViewModel 层
│   ├── Models/                   # 数据模型
│   ├── Services/                 # 服务层
│   │   ├── Interfaces/           # 服务接口
│   │   └── CoreWrapper/          # C++ DLL 调用封装
│   ├── Styles/                   # 样式资源
│   └── Utils/                    # 工具类
└── WindowsOptimizerCore/         # C++ 核心层 DLL
    ├── include/                  # 公共头文件
    └── src/
        ├── CoreCleanup/          # 系统清理模块
        ├── CoreGameBoost/        # 游戏加速模块
        ├── CoreHardware/         # 硬件监控模块
        ├── CoreMemory/           # 内存优化模块
        ├── CoreStartup/          # 启动管理模块
        ├── CoreCommon/           # 公共基础
        └── Exports/              # DLL 导出接口
```

## 技术栈

- **前端**: C# WPF (.NET 8.0), MVVM 模式
- **核心层**: C++ (C++20), Windows API
- **数据库**: SQLite
- **图表**: LiveCharts2

## 构建要求

- Visual Studio 2022
- .NET 8.0 SDK
- Windows SDK 10.0
- C++ 桌面开发工作负载

## 构建步骤

1. 使用 Visual Studio 打开 `WindowsOptimizer.sln`
2. 选择 `Release | x64` 配置
3. 生成解决方案

## 功能模块

### 已实现
- ✅ 仪表盘 - 系统信息和实时监控
- ✅ 系统清理 - 临时文件扫描和清理
- ✅ 游戏加速 - 电源计划切换、进程优先级调整
- ✅ 内存优化 - 内存释放、进程管理
- ✅ 启动管理 - 启动项枚举和开关
- ✅ 硬件监控 - CPU/内存/GPU 实时监控

### 待实现
- ⬜ 浏览器缓存清理
- ⬜ 注册表清理
- ⬜ FPS 实时监控浮窗
- ⬜ 网络优化
- ⬜ 磁盘碎片分析

## 注意事项

- 应用需要管理员权限运行
- 清理操作前建议备份重要数据
- 部分功能在没有 C++ DLL 时会使用托管代码回退实现
