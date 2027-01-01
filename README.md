![Veyra for Windows (Android mirroring, control and recording)](docs/media/hero.png)

<p align="center">
  <a href="https://github.com/TimThereis3n/Veyra/releases/download/v1.0.0-beta.2/Veyra-1.0.0-beta.2-win-x64.zip"><img src="docs/media/windows.svg" alt="Veyra 1.0.0-beta.2 for Windows x64"></a>
  <a href="https://github.com/TimThereis3n/Veyra/releases/tag/v1.0.0-beta.2"><img src="https://img.shields.io/github/downloads/TimThereis3n/Veyra/v1.0.0-beta.2/Veyra-1.0.0-beta.2-win-x64.zip?label=Windows%20downloads&amp;color=087965&amp;displayAssetName=false" alt="Windows beta downloads"></a>
  <a href="UPSTREAM.md"><img src="docs/media/engine.svg" alt="Based on scrcpy 5.2"></a>
  <a href="LICENSE"><img src="docs/media/license.svg" alt="Apache 2.0 license"></a>
  <a href="https://github.com/TimThereis3n/Veyra/actions/workflows/gui.yml"><img src="https://github.com/TimThereis3n/Veyra/actions/workflows/gui.yml/badge.svg?branch=main" alt="Windows build"></a>
</p>

<p align="center">
  <a href="https://github.com/TimThereis3n/Veyra/releases/download/v1.0.0-beta.2/Veyra-1.0.0-beta.2-win-x64.zip"><strong>Download Windows beta</strong></a> · <a href="#quick-start">Quick start</a> · <a href="README.zh-CN.md">简体中文</a>
</p>

**Veyra** is an independent Windows app for mirroring and controlling Android devices, built on [scrcpy 5.2](https://github.com/Genymobile/scrcpy/tree/v5.2). Connect over USB or Wi-Fi to control your phone with a keyboard and mouse, take screenshots and record your screen.

![Veyra device manager in light and dark themes during a USB session](docs/media/themes.png)

## Features

- **Floating toolbar.** Dock the toolbar on any edge of the mirror window. When the toolbar is collapsed, click the teal line to expand it.
- **Smart touch.** Veyra converts mouse wheel movements into swipes that start at the pointer. Position the pointer over a feed, product list or comment panel to scroll through it.
- **Live picture controls.** Adjust brightness, contrast, saturation and warmth, or switch between presets such as Low blue light, Eye comfort, Paper and Night.
- **Profiles.** Save video, audio, device control and window settings together. Picture profiles store brightness, contrast, saturation and warmth separately.
- **System tray.** Closing the dashboard keeps mirroring and recording active by default. Right-click the tray icon and choose **Exit Veyra** to quit.

Picture adjustments apply immediately to all mirror windows on your PC. Your phone screen and recordings retain their original colors.

![Toolbar animation and a comparison of Standard, Paper and Night modes](docs/media/controls.gif)

*This animation illustrates the controls using a mock phone wallpaper.*

## Download

[**Veyra-1.0.0-beta.2-win-x64.zip**](https://github.com/TimThereis3n/Veyra/releases/download/v1.0.0-beta.2/Veyra-1.0.0-beta.2-win-x64.zip) · [SHA-256](https://github.com/TimThereis3n/Veyra/releases/download/v1.0.0-beta.2/Veyra-1.0.0-beta.2-win-x64.zip.sha256) · [Beta notes and source](https://github.com/TimThereis3n/Veyra/releases/tag/v1.0.0-beta.2)

The portable ZIP includes ADB, the mirroring engine and the .NET Desktop Runtime. The Veyra executables in this beta are unsigned. We are investigating intermittent disconnects.

## Quick start

1. Extract the entire ZIP to a writable folder. Keep all subfolders in place and run **Veyra.exe**.
2. Enable developer mode on your phone, turn on **USB debugging** under **Developer options** and connect it with a USB data cable. Approve the debugging request on your phone if you trust the computer.
3. In **Devices**, select your phone and click **Mirror**. To record the session from the start, click **Record** instead.

On first launch, Veyra follows the Windows theme and display language. It uses Simplified Chinese for Chinese locales and English for all others. You can change both preferences in **Settings → Appearance**.

### Wi-Fi connection

Connect your phone and PC to the same Wi-Fi network. On your phone, enable **Wireless debugging** under **Developer options**. Pair the phone with your PC using ADB before connecting for the first time.

Open **Connect via Wi-Fi** in Veyra and select your phone from the list of devices discovered on the network. If it doesn’t appear, enter the IP address and connection port shown on the main **Wireless debugging** screen.

The pairing dialog uses a separate port. The connection port can change when you switch networks or restart wireless debugging. Check the address and port before connecting manually.

### Quick reference

| Task | Where to go |
| --- | --- |
| Switch picture modes | Floating toolbar → More actions → Picture profile |
| Adjust brightness, contrast, saturation or warmth | Mirroring → Picture settings |
| Switch between Smart touch and Native wheel | Mirroring → Mouse settings → Mouse wheel |
| Find videos and screenshots | Recordings |
| Change language | Settings → Appearance → Language |

## Troubleshooting

<details>
<summary>My phone doesn't appear or the connection drops</summary>

For USB connections, check that the cable supports data transfer, approve the debugging prompt on your phone and refresh **Devices**. Some phones require a Windows USB driver from the manufacturer.

If the connection drops, note the connection type, how long the session ran and whether the device still appears in the list. In **Logs**, select **Copy log summary**. Review the text before sharing it. Raw logs can contain device IDs, IP addresses and local paths.

</details>

<details>
<summary>The mirror goes black on the lock screen or in certain apps</summary>

Some phones hide the lock screen during mirroring. Unlock your phone directly. Apps can also restrict screen capture, so protected content may appear black.

</details>

<details>
<summary>Where are my settings and recordings after an upgrade?</summary>

If Veyra has no settings file yet, it tries to import your previous scrcpy GUI settings, including the recordings folder. Open **Recordings** to check the folder location. Veyra stores settings and connection diagnostics in <code>%LOCALAPPDATA%\Veyra</code>.

</details>

<details>
<summary>Why are live picture controls or Smart touch unavailable?</summary>

Both features require the enhanced client. If you selected an external engine, stop all sessions and select the bundled <code>scrcpy-win64-v5.2</code> folder in **Settings**.

</details>

## Build and contribute

Follow the [Windows build guide](docs/building.md) to compile Veyra and run the tests. When reporting a bug, include your Windows and Android versions, connection type, steps to reproduce and a log summary. For pull requests, describe the change and how you tested it.

[Contributing](CONTRIBUTING.md) · [Security](SECURITY.md) · [Code of conduct](CODE_OF_CONDUCT.md) · [Changelog](CHANGELOG.md)

## Credits and license

Thanks to Romain Vimont, Genymobile and the [scrcpy contributors](https://github.com/Genymobile/scrcpy). Veyra is an unofficial Windows edition of scrcpy, maintained independently and without upstream endorsement.

[Apache 2.0](LICENSE) · [Upstream changes](UPSTREAM.md) · [Third-party notices](THIRD_PARTY_NOTICES.md)
