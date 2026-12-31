# Veyra changelog

## 1.0.0 — release candidate

First independent Veyra release for Windows x64, based on scrcpy 5.2.

- Portable desktop app with a bundled .NET runtime, ADB and the standard and enhanced clients.
- USB and paired Wi-Fi connections, named devices, profiles, recording and screenshots.
- Light and dark themes, English and Simplified Chinese, Windows snapping and collapsible edge controls.
- Smart touch scrolling and six live picture presets plus saved custom adjustments.
- Import of previous GUI preferences and recognition of earlier recordings.
- Connection diagnostics after unexpected exits and a sanitized log export.

### Known limitations

Protected Android content may appear black. Wireless debugging may require prior ADB pairing. Intermittent disconnections have been reported in both Veyra and the original client. The cause remains unconfirmed.

## Earlier development builds

The old Windows GUI used separate version numbers. Its 2.x development builds predate Veyra 1.0.0.


### 2.3.5 · Windows x64 release candidate

* Self-contained .NET 10 Windows desktop package with bundled scrcpy 5.2, ADB and enhanced controls.
* Copy safe log exports times and localized categories without raw details.
* Replaced personal-looking preview data with a demo device.
* Verified dependency downloads, generated SHA-256 manifests and integrated native, GUI and window movement tests.

### 2.3.4

* Unified title placement and rounded edge indicators.

