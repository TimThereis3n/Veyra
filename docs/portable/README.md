# Veyra 1.0.0-beta.1 for Windows

![Veyra](docs/Veyra.png)

[简体中文](README.zh-CN.md) · **Unofficial Windows x64 derivative of [scrcpy](https://github.com/Genymobile/scrcpy) 5.2**

Mirror and control Android devices. Manage USB and paired Wi-Fi devices, save profiles, record video, tune preview colors and scroll with simulated touch gestures. Windows snapping, collapsible controls, light and dark themes, English and Simplified Chinese are supported.

## Run the portable edition

1. Extract the entire Veyra-1.0.0-beta.1-win-x64.zip archive to a writable folder. Keep the engine directory beside **Veyra.exe**.
2. Run **Veyra.exe**. The .NET 10 desktop runtime, ADB and both clients are included. No runtime or engine download is needed. Windows may require a USB driver for your phone.
3. Enable USB debugging and approve your own computer on the phone. Select the device and click **Mirror**. For Wi-Fi, pair the device first and use the connection port, not the pairing port.
4. Select **Settings → Language** to change languages. If an old custom engine is configured, switch back to the bundled engine for enhanced controls.

On first use, existing scrcpy GUI preferences and the recordings folder are reused if available. Settings and connection diagnostics use %LOCALAPPDATA%\Veyra. Share **Copy safe log** for support. Raw logs can include IPs, file paths and device identifiers. Protected screens may appear black. Unlock on your phone.

## Picture modes

Choose Mirroring → Live picture controls, or More → Picture mode on the floating toolbar. Standard, Low blue light, Eye comfort, Night, Paper and Vivid adjust the desktop preview. Custom recalls your last manual values. Phone and recording colors stay unchanged.

## Build and attribution

See [upstream sources](https://github.com/Genymobile/scrcpy/tree/v5.2) for the original engine. For this GUI use `pwsh -File ./build.ps1` as described in `docs/building.md`. Source and release archives serve different purposes. For normal use choose the Windows x64 archive.

Thanks to Romain Vimont, Genymobile and all scrcpy contributors. The upstream project does not publish or endorse this build. Our GUI and client changes are distributed under [Apache-2.0](LICENSE). See [upstream changes](UPSTREAM.md) and [third-party notices](THIRD_PARTY_NOTICES.md).
