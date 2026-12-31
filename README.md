![Veyra — Mirror, control and record Android on Windows](docs/media/hero.png)

<p align="center">
  <a href="https://github.com/TimThereis3n/Veyra/releases/download/v1.0.0-beta.1/Veyra-1.0.0-beta.1-win-x64.zip"><img src="docs/media/windows.svg" alt="Veyra 1.0.0-beta.1 for Windows x64"></a>
  <a href="https://github.com/TimThereis3n/Veyra/releases/tag/v1.0.0-beta.1"><img src="https://img.shields.io/github/downloads/TimThereis3n/Veyra/v1.0.0-beta.1/Veyra-1.0.0-beta.1-win-x64.zip?label=Windows%20downloads&amp;color=087965&amp;displayAssetName=false" alt="Windows beta downloads"></a>
  <a href="UPSTREAM.md"><img src="docs/media/engine.svg" alt="Based on scrcpy 5.2"></a>
  <a href="LICENSE"><img src="docs/media/license.svg" alt="Apache 2.0 license"></a>
  <a href="https://github.com/TimThereis3n/Veyra/actions/workflows/gui.yml"><img src="https://github.com/TimThereis3n/Veyra/actions/workflows/gui.yml/badge.svg?branch=main" alt="Windows build"></a>
</p>

<p align="center">
  <a href="https://github.com/TimThereis3n/Veyra/releases/download/v1.0.0-beta.1/Veyra-1.0.0-beta.1-win-x64.zip"><strong>↓ Download Windows beta</strong></a> · <a href="#quick-start">Quick start</a> · <a href="README.zh-CN.md">简体中文</a>
</p>

**Veyra** lets you use your Android phone from a Windows desktop. Connect over USB or Wi-Fi, snap the mirror beside your work and use your mouse and keyboard to control the phone. Veyra is an independent project built on [scrcpy 5.2](https://github.com/Genymobile/scrcpy/tree/v5.2).

![Veyra device manager in light and dark themes, with a USB mirror running](docs/media/themes.png)

## While you mirror

- **Keep the screen clear.** Dock the toolbar on any edge. Hide it while watching a video, then click the teal line to bring it back.
- **Scroll with your mouse.** Smart touch turns wheel input into swipes that start under the pointer. Place it over a list or a comment panel to scroll there.
- **Adjust the desktop preview.** Try Paper for reading or Night for a dimmer view. Your phone and recordings keep their original colors.
- **Reuse a setup.** Save resolution, frame rate and bit rate in a profile. Choose **Record** to capture a session.

![Illustration of the toolbar expanding from the edge and the preview switching between Standard, Paper and Night](docs/media/controls.gif)

*Illustration of the floating toolbar and picture modes. The phone wallpaper is a mockup.*

## Download

[**Veyra-1.0.0-beta.1-win-x64.zip**](https://github.com/TimThereis3n/Veyra/releases/download/v1.0.0-beta.1/Veyra-1.0.0-beta.1-win-x64.zip) · [SHA-256](https://github.com/TimThereis3n/Veyra/releases/download/v1.0.0-beta.1/Veyra-1.0.0-beta.1-win-x64.zip.sha256) · [Beta notes and source](https://github.com/TimThereis3n/Veyra/releases/tag/v1.0.0-beta.1)

This portable beta includes ADB, the mirroring engine and the .NET desktop runtime. The executables are unsigned. Intermittent disconnects are under investigation.

## Quick start

1. Extract the **entire ZIP** to a writable folder. Keep the engine folder beside **Veyra.exe** and open the app.
2. Enable **USB debugging** on your phone. Connect a USB data cable and authorize your computer on the phone.
3. In **Devices**, select your phone and click **Mirror**.

**Prefer Wi-Fi?** Pair the phone with ADB first. Open **Connect via Wi-Fi** and enter the IP address and connection port from the main Wireless debugging screen. The pairing dialog uses a different port.

### Find a control

| Task | Where to go |
| --- | --- |
| Switch picture modes | Floating toolbar → More actions → Picture mode |
| Edit brightness, contrast, saturation or warmth | Mirroring → Live picture controls |
| Switch between simulated swipes and native scrolling | Mirroring → Mouse wheel |
| Find videos and screenshots | Recordings |
| Change language | Settings → Language |

## Troubleshooting

<details>
<summary>My phone does not appear, or the connection drops</summary>

Check that the cable carries data, approve the debugging prompt and refresh **Devices**. Some phones need a Windows USB driver. For a dropped connection, open **Logs** and use **Copy safe log** before sharing. Raw logs can contain device identifiers, addresses and local paths.

</details>

<details>
<summary>The mirror goes black on the lock screen</summary>

Unlock the phone on the device. Android can hide protected content from screen capture.

</details>

<details>
<summary>Where did my settings go after upgrading?</summary>

Veyra imports previous scrcpy GUI preferences on first use, including the recordings folder. New settings and diagnostics live in <code>%LOCALAPPDATA%\Veyra</code>. If picture controls are unavailable, select the bundled engine in Settings.

</details>

## Build and contribute

Follow the [Windows build guide](docs/building.md) to compile and run the checks. For a bug report, include the Windows and Android versions, connection type, steps to reproduce and a sanitized log. For a code change, describe the affected behavior and how you tested it.

[Contributing](CONTRIBUTING.md) · [Security](SECURITY.md) · [Code of conduct](CODE_OF_CONDUCT.md) · [Changelog](CHANGELOG.md)

## Credits and license

Thanks to Romain Vimont, Genymobile and the [scrcpy contributors](https://github.com/Genymobile/scrcpy). This independently maintained Windows edition is unofficial and has no upstream endorsement.

[Apache 2.0](LICENSE) · [Upstream changes](UPSTREAM.md) · [Third-party notices](THIRD_PARTY_NOTICES.md)
