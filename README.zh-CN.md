![Veyra，在 Windows 上投屏、操控和录制安卓手机画面](docs/media/hero-zh.png)

<p align="center">
  <a href="https://github.com/TimThereis3n/Veyra/releases/download/v1.0.0-beta.1/Veyra-1.0.0-beta.1-win-x64.zip"><img src="docs/media/windows.svg" alt="Veyra 1.0.0-beta.1，适用于 Windows x64"></a>
  <a href="https://github.com/TimThereis3n/Veyra/releases/tag/v1.0.0-beta.1"><img src="https://img.shields.io/github/downloads/TimThereis3n/Veyra/v1.0.0-beta.1/Veyra-1.0.0-beta.1-win-x64.zip?label=Windows%20downloads&amp;color=087965&amp;displayAssetName=false" alt="Windows 测试版下载量"></a>
  <a href="UPSTREAM.md"><img src="docs/media/engine.svg" alt="基于 scrcpy 5.2"></a>
  <a href="LICENSE"><img src="docs/media/license.svg" alt="Apache 2.0 许可证"></a>
  <a href="https://github.com/TimThereis3n/Veyra/actions/workflows/gui.yml"><img src="https://github.com/TimThereis3n/Veyra/actions/workflows/gui.yml/badge.svg?branch=main" alt="Windows 构建状态"></a>
</p>

<p align="center">
  <a href="https://github.com/TimThereis3n/Veyra/releases/download/v1.0.0-beta.1/Veyra-1.0.0-beta.1-win-x64.zip"><strong>下载 Windows 测试版</strong></a> · <a href="#快速上手">快速上手</a> · <a href="README.md">English</a>
</p>

**Veyra** 是一款基于 [scrcpy 5.2](https://github.com/Genymobile/scrcpy/tree/v5.2) 独立开发的 Windows 平台 Android 投屏与控制工具。支持通过 USB 或 Wi-Fi 连接设备，使用键盘和鼠标操作手机，并提供屏幕录制、实时画面调节和配置方案管理等功能。

![Veyra 浅色与深色主题下的设备管理界面](docs/media/themes.png)

## 主要功能

- **悬浮工具栏**可停靠在投屏窗口的任意一侧。收起后，点击窗口边缘的青绿色细条即可展开。
- **智能触控**将鼠标滚轮操作转换为从指针位置开始的滑动手势，适用于商品列表、信息流和视频评论区等场景。
- **画面调节**支持实时调整亮度、对比度、饱和度和色温，也支持切换多种显示模式，例如低蓝光、柔和护眼、纸质阅读和夜间模式。
- **配置方案**可保存分辨率、帧率上限、视频码率和编码格式等参数，方便在不同使用场景下切换。

请注意，画面调节会即时应用于电脑上的所有投屏窗口。手机屏幕和录制视频的色彩保持不变。

![悬浮工具栏收放及标准、纸质阅读、夜间模式对比](docs/media/controls.gif)

*以上动画为功能示意，手机壁纸为模拟素材。*

## 下载

[**Veyra-1.0.0-beta.1-win-x64.zip**](https://github.com/TimThereis3n/Veyra/releases/download/v1.0.0-beta.1/Veyra-1.0.0-beta.1-win-x64.zip) · [SHA-256 校验值](https://github.com/TimThereis3n/Veyra/releases/download/v1.0.0-beta.1/Veyra-1.0.0-beta.1-win-x64.zip.sha256) · [测试版说明与源码](https://github.com/TimThereis3n/Veyra/releases/tag/v1.0.0-beta.1)

Veyra 采用便携式分发，内置 ADB、投屏引擎和 .NET 桌面运行时，无需单独安装这些组件。当前测试版的 Veyra 程序尚未签名，偶发断线问题仍在排查中。

## 快速上手

1. 将压缩包完整解压到可写入的文件夹，保留所有子目录，双击 **Veyra.exe**。
2. 在手机上开启 USB 调试，使用支持数据传输的 USB 线连接电脑。在手机上确认调试请求，授权你信任的电脑。
3. 在“设备管理”中选择手机，点击“开始投屏”。如需录制，请在启动时选择“录制投屏”。

首次启动时，界面默认为英文。在 **Settings → Language** 中选择 **Simplified Chinese** 可切换为简体中文。

### 无线连接

开启手机的无线调试功能，首次连接前请通过 ADB 完成配对。在 Veyra 中打开“无线连接”，选择自动发现的设备地址，或手动输入手机“无线调试”主页显示的 IP 地址和连接端口。

请注意，配对码弹窗中的端口仅用于配对。重新开启无线调试后，请核对当前的连接端口。

### 常用入口

| 操作 | 位置 |
| --- | --- |
| 快速切换画面模式 | 悬浮工具栏 → 更多操作 → 画面模式 |
| 调节亮度、对比度、饱和度和色温 | 投屏配置 → 实时画面调节 |
| 切换智能触控与原生滚轮 | 投屏配置 → 滚轮模式 |
| 查找视频与截图 | 录制管理 |
| 更改界面语言 | 设置 → 语言 |

## 常见问题

<details>
<summary>找不到手机或投屏中途断开怎么办？</summary>

使用 USB 连接时，请检查数据线是否支持数据传输，并在手机上确认调试授权，然后刷新设备列表。部分机型需要安装对应的 Windows USB 驱动。

如果投屏中途断开，请记录连接方式、断开前的投屏时长，以及设备是否仍在列表中。在“运行日志”中点击“复制脱敏日志”，检查内容后再提交。原始日志可能包含设备标识、IP 地址和本机路径。

</details>

<details>
<summary>为什么锁屏或打开某些应用时投屏画面变黑？</summary>

部分手机会在锁屏时隐藏投屏画面，请在手机上解锁。某些应用会限制屏幕捕获，受保护的内容可能在投屏窗口中显示为黑屏。

</details>

<details>
<summary>升级后，设置和录制文件保存在哪里？</summary>

如果尚无 Veyra 配置文件，程序会尝试读取旧版 scrcpy GUI 的设置，包括录制目录。可在“录制管理”中查看保存位置。Veyra 将设置和连接诊断日志保存在 <code>%LOCALAPPDATA%\Veyra</code>。

</details>

<details>
<summary>为什么无法使用实时画面调节或智能触控？</summary>

这两项功能需要 Veyra 的增强客户端。如果之前选择了外部引擎，请结束所有投屏，在“设置”中将投屏引擎目录切换到便携包内的 <code>scrcpy-win64-v5.2</code>。

</details>

## 构建与参与

编译和测试步骤见 [Windows 构建指南](docs/building.md)。反馈问题时，请附上 Windows 和 Android 版本、连接方式、复现步骤及脱敏日志。提交代码时，请说明改动影响和测试方法。

[贡献指南](CONTRIBUTING.md) · [安全反馈](SECURITY.md) · [行为规范](CODE_OF_CONDUCT.md) · [更新记录](CHANGELOG.md)

## 致谢与许可

感谢 Romain Vimont、Genymobile 和 [scrcpy 的所有贡献者](https://github.com/Genymobile/scrcpy)。Veyra 是独立维护的非官方 Windows 版本，未获上游项目背书。

[Apache 2.0 许可证](LICENSE) · [上游差异](UPSTREAM.md) · [第三方声明](THIRD_PARTY_NOTICES.md)
