# Veyra 1.0.0-beta.2 for Windows

![Veyra](docs/Veyra.png)

[简体中文](README.zh-CN.md) · **Unofficial Windows x64 derivative of [scrcpy](https://github.com/Genymobile/scrcpy) 5.2**

Mirror and control Android devices over USB or paired Wi-Fi. Veyra supports Windows snapping, a collapsible toolbar, saved profiles, recording, light and dark themes, English and Simplified Chinese.

## Run the portable edition

1. Extract `Veyra-1.0.0-beta.2-win-x64.zip` to a writable folder. Keep all subfolders in place and run **Veyra.exe**.
2. Enable USB debugging on your phone. Connect a USB data cable and approve the request if you trust this computer. Some phones require a Windows USB driver.
3. In **Devices**, select your phone and click **Mirror** or **Record**.

To connect over Wi-Fi, pair the phone with ADB first. Open **Connect via Wi-Fi** and select a discovered address or enter the IP address and connection port from the main **Wireless debugging** screen. The pairing dialog uses a separate port.

The ZIP includes the .NET 10 Desktop Runtime, ADB, the original scrcpy client and the enhanced Veyra client. To change the interface language, open **Settings → Language**.

On first launch, Veyra follows the Windows app theme and display language. Chinese locales use Simplified Chinese. Other locales use English.

Closing the dashboard keeps the session running by default. To quit, choose **Exit Veyra** in the tray menu. Choose a save location after capturing a screenshot or stopping a recording. Canceling discards the screenshot but keeps the video in the original recording folder.

## Picture and mouse controls

Open **Mirroring → Picture settings** or select **More actions → Picture profile** on the floating toolbar. Choose Standard, Low blue light, Eye comfort, Night, Paper or Vivid. Select Custom to restore your last manual adjustments.

Changes apply immediately to all mirror windows. Colors on your phone and in recordings stay the same.

Smart touch converts mouse wheel movements into swipes at the pointer. If Smart touch or live picture controls are unavailable, stop all sessions and select the bundled `scrcpy-win64-v5.2` folder in **Settings**.

## Settings and troubleshooting

- If Veyra has no settings file yet, it tries to import your previous scrcpy GUI settings, including the recordings folder. Open **Recordings** to check the folder location.
- Veyra stores settings and connection diagnostics in `%LOCALAPPDATA%\Veyra`.
- If the mirror goes black when the phone locks, unlock your phone directly. Certain apps also restrict screen capture.
- We are investigating intermittent disconnects. Note the connection type and session duration. Select **Logs → Copy log summary** and review the text before sharing. Raw logs can contain IP addresses, file paths and device IDs.

## Source and license

To build Veyra, run `pwsh -File ./build.ps1` from the source tree as described in `docs/building.md`. See the [scrcpy sources](https://github.com/Genymobile/scrcpy/tree/v5.2) for the original engine.

Thanks to Romain Vimont, Genymobile and all scrcpy contributors. The upstream project does not publish or endorse this build. The GUI and client changes use the [Apache 2.0 license](LICENSE). See [upstream changes](UPSTREAM.md) and [third-party notices](THIRD_PARTY_NOTICES.md).
