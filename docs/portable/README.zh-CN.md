# Veyra 1.0.0-beta.1 Windows 版

![Veyra](docs/Veyra.png)

[English](README.md) · 基于 [scrcpy 5.2](https://github.com/Genymobile/scrcpy/tree/v5.2) 独立开发的非官方 Windows x64 版本。

支持 USB 和已配对无线设备、投屏控制、录制、配置方案、实时画面调节、滚轮模拟触控、原生贴靠及可折叠工具栏。

## 快速使用

1. 下载 Veyra-1.0.0-beta.1-win-x64.zip，完整解压，双击 **Veyra.exe**。请保留同目录下的引擎文件夹。已包含 .NET 10 桌面运行时、ADB、官方及增强客户端，无需首次联网下载。
2. 手机开启 USB 调试，用数据线连接，在手机上确认信任自己的电脑。部分设备需要 Windows USB 驱动。无线调试请先完成配对，再使用连接端口。
3. 点击 **Mirror** 开始投屏。首次默认英文，在 **Settings → Language → Simplified Chinese** 切换中文。已设置外部引擎的用户可切回随包引擎使用增强功能。
4. 受保护画面可能显示为黑屏，请在手机上解锁。首次运行会沿用旧版设置与录制目录。新配置和连接诊断位于 %LOCALAPPDATA%\Veyra。反馈问题请选择“复制脱敏日志”，原始日志可能包含路径、设备标识和地址。

在投屏配置的实时画面调节区或工具栏的更多操作菜单里选择画面模式，所有投屏窗口即时生效。选择自定义可找回手动调节的参数。

源码构建说明见源码目录 docs/building.md。感谢 Romain Vimont、Genymobile 和所有 scrcpy 贡献者。本项目自行维护，未获官方背书。新增 GUI 与客户端改动使用 [Apache 2.0](LICENSE)。详见 [上游差异](UPSTREAM.md) 和 [第三方声明](THIRD_PARTY_NOTICES.md)。
