![Veyra，在 Windows 上投屏、操控和录制安卓手机画面](docs/media/hero-zh.png)

<p align="center">
  <a href="https://github.com/TimThereis3n/Veyra/releases/download/v1.0.0-beta.1/Veyra-1.0.0-beta.1-win-x64.zip"><img src="docs/media/windows.svg" alt="Veyra 1.0.0-beta.1，适用于 Windows x64"></a>
  <a href="https://github.com/TimThereis3n/Veyra/releases/tag/v1.0.0-beta.1"><img src="https://img.shields.io/github/downloads/TimThereis3n/Veyra/v1.0.0-beta.1/Veyra-1.0.0-beta.1-win-x64.zip?label=Windows%20downloads&amp;color=087965&amp;displayAssetName=false" alt="Windows 测试版下载量"></a>
  <a href="UPSTREAM.md"><img src="docs/media/engine.svg" alt="基于 scrcpy 5.2"></a>
  <a href="LICENSE"><img src="docs/media/license.svg" alt="Apache 2.0 许可证"></a>
  <a href="https://github.com/TimThereis3n/Veyra/actions/workflows/gui.yml"><img src="https://github.com/TimThereis3n/Veyra/actions/workflows/gui.yml/badge.svg?branch=main" alt="Windows 构建状态"></a>
</p>

<p align="center">
  <a href="https://github.com/TimThereis3n/Veyra/releases/download/v1.0.0-beta.1/Veyra-1.0.0-beta.1-win-x64.zip"><strong>↓ 下载 Windows 测试版</strong></a> · <a href="#快速上手">快速上手</a> · <a href="README.md">English</a>
</p>

**Veyra** 让你在 Windows 桌面上直接操作安卓手机。通过 USB 或无线网络连接，把投屏窗口贴靠在工作窗口旁，就能用鼠标和键盘操作手机。Veyra 基于 [scrcpy 5.2](https://github.com/Genymobile/scrcpy/tree/v5.2) 独立开发。

![Veyra 浅色与深色设备管理界面，展示 USB 投屏状态](docs/media/themes.png)

## 投屏时可以做什么

- **给画面留出空间。** 工具栏可以停靠在窗口四边。看视频时收起，点击边缘的青绿细条就能重新展开。
- **用滚轮滑动手机页面。** 智能触控会在鼠标指针所在位置模拟手指滑动。想浏览评论时，把鼠标移到评论区再滚动。
- **只调整电脑上的画面。** 看长文可以切换到纸质阅读，晚上可以用夜间模式降低亮度。手机和录制文件保留原色。
- **复用常用配置。** 将分辨率、帧率和码率保存为方案。需要留存操作过程时，点击「录制投屏」。

![工具栏从青绿细条展开，右侧依次演示标准、纸质阅读和夜间模式](docs/media/controls.gif)

*左侧演示工具栏收放，右侧对比画面模式。动画与手机壁纸为示意素材。*

## 下载

[**Veyra-1.0.0-beta.1-win-x64.zip**](https://github.com/TimThereis3n/Veyra/releases/download/v1.0.0-beta.1/Veyra-1.0.0-beta.1-win-x64.zip) · [SHA-256 校验值](https://github.com/TimThereis3n/Veyra/releases/download/v1.0.0-beta.1/Veyra-1.0.0-beta.1-win-x64.zip.sha256) · [测试版说明与源码](https://github.com/TimThereis3n/Veyra/releases/tag/v1.0.0-beta.1)

便携包已包含 ADB、投屏引擎和 .NET 桌面运行时。Veyra 程序尚未签名，偶发断线仍在调查中。

## 快速上手

1. **完整解压**到可写入的文件夹，保留引擎子目录，双击 **Veyra.exe**。首次启动默认英文，可在 **Settings → Language → Simplified Chinese** 切换到简体中文。
2. 手机开启 **USB 调试**，用数据线连接电脑，在手机上确认允许自己的电脑调试。
3. 在「设备管理」中选中手机，点击「开始投屏」。

**想用无线连接？** 请先通过 ADB 配对。在「无线连接」中填写手机「无线调试」主页上的 IP 地址和连接端口。配对码弹窗中的端口仅用于配对。

### 功能速查

| 想要做什么 | 在哪里操作 |
| --- | --- |
| 快速切换画面模式 | 悬浮工具栏 → 更多操作 → 画面模式 |
| 调节亮度、对比度、饱和度和色温 | 投屏配置 → 实时画面调节 |
| 切换智能触控与原生滚轮 | 投屏配置 → 滚轮模式 |
| 查找视频与截图 | 录制管理 |
| 更改界面语言 | 设置 → 语言 |

## 常见问题

<details>
<summary>找不到手机，或者投屏中途断开怎么办？</summary>

确认数据线支持传输数据，在手机上允许调试，再刷新设备列表。部分机型需要安装 Windows USB 驱动。遇到断线时，请打开「运行日志」，使用「复制脱敏日志」后再分享。原始日志可能包含设备标识、地址和本机路径。

</details>

<details>
<summary>为什么手机锁屏后投屏画面变黑？</summary>

请直接在手机上解锁。Android 可能会隐藏受保护的画面。

</details>

<details>
<summary>升级后，之前的设置和录制文件在哪里？</summary>

首次运行时，Veyra 会尝试导入旧版 scrcpy GUI 的偏好设置，沿用之前的录制目录。新设置与连接诊断保存在 <code>%LOCALAPPDATA%\Veyra</code>。如果画面调节不可用，请在设置中切回随包提供的投屏引擎。

</details>

## 构建与参与

按 [Windows 构建指南](docs/building.md) 编译并运行测试。反馈问题时，请附上 Windows 和 Android 版本、连接方式、复现步骤及脱敏日志。提交代码时，请说明改动影响和验证方法。

[贡献指南](CONTRIBUTING.md) · [安全反馈](SECURITY.md) · [行为规范](CODE_OF_CONDUCT.md) · [更新记录](CHANGELOG.md)

## 致谢与许可

感谢 Romain Vimont、Genymobile 和 [scrcpy 的所有贡献者](https://github.com/Genymobile/scrcpy)。Veyra 是独立维护的非官方 Windows 衍生项目，未获上游官方背书。

[Apache 2.0 许可证](LICENSE) · [上游差异](UPSTREAM.md) · [第三方声明](THIRD_PARTY_NOTICES.md)
