# Veyra Changelog

## 1.0.0-beta.2

- Closing the dashboard now keeps mirroring and recording active by default. Change this in Settings or quit from the system tray.
- Save picture profiles separately from mirroring profiles. The profile details show which settings each one stores.
- Mirror windows support rounded corners, colored borders and a toolbar that adapts to the available space.
- The bundled client sends rotation requests directly. A gray mask covers the window during orientation changes until the new frame is ready.
- Choose where to save screenshots and completed recordings. Canceling discards a screenshot but keeps a recording in its original folder.
- New installations follow the Windows app theme and display language. Chinese locales use Simplified Chinese and other locales use English.
- Some apps restrict orientation changes. Intermittent disconnects remain under investigation.
- Revised English and Simplified Chinese interface text and documentation. In Logs, **Copy safe log** is now **Copy log summary**.
- Added UTF-8 validation to the source checks.

## 1.0.0-beta.1

Veyra's first Windows x64 beta uses scrcpy 5.2.

- Portable desktop package bundling the .NET Desktop Runtime, ADB, and both the standard and enhanced clients.
- USB and paired Wi-Fi connections, device naming, saved profiles, session recording, and screenshots.
- Light and dark themes, English and Simplified Chinese UI, native Windows snapping, and a collapsible edge toolbar.
- Smart touch wheel scrolling, six live desktop-only picture presets, and saved custom color adjustments.
- Veyra tries to import previous GUI settings, including the recordings folder, when it has no settings file of its own.
- Connection diagnostics after unexpected exits and a log summary export.

### Known limitations

- Protected Android apps and lock screens may appear black.
- Wireless debugging may require prior ADB pairing.
- Intermittent disconnects have been reported in both Veyra and the upstream client. The cause remains unknown.

## Earlier development builds

The Windows GUI used 2.x version numbers before the project adopted the Veyra name.

### 2.3.5 (Windows x64 release candidate)

- Self-contained .NET 10 Windows desktop package with bundled scrcpy 5.2, ADB, and enhanced controls.
- `Copy safe log` exports timestamps and localized categories without raw device or path details.
- Switched preview screenshots and test fixtures to a demo device.
- Added dependency checksum verification, SHA-256 manifest generation, and integrated native, GUI, and window-movement tests.

### 2.3.4

- Unified title placement and rounded edge indicators.
