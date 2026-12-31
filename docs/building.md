# Veyra Windows x64 build

Use Windows x64 and PowerShell 7.2+, .NET SDK 10.0.405 (see global.json), Python 3.11.8+ with tarfile data filters, and a MinGW-w64 x64 toolchain on PATH providing gcc and windres. The local validation used GCC 8.1 with POSIX threads. Use a clean source copy. Run from the project root in a fresh shell.

```powershell
pwsh -NoProfile -File ./build.ps1
```

The build downloads pinned scrcpy 5.2, Windows Platform-Tools and archives referenced by app/deps, validates SHA-256, compiles the enhanced native client, runs the C tests and the cross-process motion probe, publishes a self-contained GUI and runs off-screen checks with a demo device. It tests both clients with --version and verifies each ZIP entry. A phone is unnecessary. User settings are not loaded in test mode.

Each successful run creates artifacts/<id>/portable, a sibling Windows x64 ZIP and its SHA-256. The source ZIP and its digest are also written there. Extract the win-x64 ZIP to run Veyra. Never upload check, bundle, obj, bin, NuGet caches or an entire development folder. Runtime DLLs unpack automatically into the user's .NET bundle cache. No administrator rights or system-wide runtime installation are needed by the GUI.

For a cached build set SCRCPY_CACHE to the directory containing the six original archives (by URL basename), and pass -Feed with a local NuGet directory containing Microsoft.NETCore.App.Runtime.win-x64, Microsoft.WindowsDesktop.App.Runtime.win-x64 and Microsoft.AspNetCore.App.Runtime.win-x64 version 10.0.16. The default downloader populates gui/obj/downloads. NuGet restores into gui/obj/nuget. Only the desktop and core runtimes are shipped. Changing SDK versions requires updating the pinned runtime version in tools/dependencies.py and the notices.

The unpacked engine for development is under gui/obj/engine. No particular source directory name is required. The Veyra workflow runs on pull requests, pushes to main and manual dispatch. Only non-PR runs retain test packages. The upstream release workflow is not installed. No workflow publishes a public release automatically.

## Source checks

Run `python -B tools/preflight.py` to check local references, version markers, common secret formats and unexpected files. The build also assembles and byte-checks a source snapshot. Use a clean checkout with no private data. Pattern checks are a supplement to manual review. The bundled Gradle wrapper JAR matches the original scrcpy commit and the Gradle 6.3 wrapper checksum. Its distribution is separately pinned to 9.6.0. The Windows GUI build uses the official prebuilt Android server and does not invoke Gradle.

## Before publishing

Test a fresh extraction on Windows without a preinstalled .NET desktop runtime, then USB authorization, wireless discovery, reconnection, protected screens, recording, live adjustments, wheel gestures, snap, multi-DPI moves and both languages. Verify archive checksums, third-party notices, device privacy and screenshots. Keep source and notices available alongside the binary.
