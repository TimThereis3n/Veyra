# Building Veyra on Windows x64

## Prerequisites

- Operating system and shell: Windows x64 with PowerShell 7.2+
- .NET SDK: `10.0.405` (see `global.json`)
- Python: `3.11.8+` (with `tarfile` data filters)
- C toolchain: MinGW-w64 x64 on `PATH` providing `gcc` and `windres` (locally validated with GCC 8.1, POSIX threads)

## Build and test

From a clean checkout in a fresh shell, run the build script at the repository root:

```powershell
pwsh -NoProfile -File ./build.ps1
```

The tests use a demo device and skip your local settings.

1. The script downloads the pinned versions of scrcpy 5.2, Windows Platform-Tools and the dependencies listed in `app/deps`. It verifies the SHA-256 checksums.
2. It compiles the enhanced native client and runs the C tests plus the cross-process motion probe.
3. It publishes a self-contained GUI, runs off-screen checks against a demo device, smoke-tests both clients with `--version`, and verifies every ZIP entry.

## Build outputs

Each successful run writes the following under `artifacts/Veyra-<version>_yyyy-MM-dd_HH-mm-ss/`:

- `portable/` (unpacked portable build)
- Windows x64 ZIP package and its `.sha256` file
- Source snapshot ZIP and its `.sha256` file

Extract the `win-x64` ZIP to run Veyra. Runtime DLLs unpack automatically into the user's .NET bundle cache, so no administrator rights or system-wide runtime installation are needed. The build extracts the development engine to `gui/obj/engine/scrcpy-win64-v5.2`. You can use any name for the repository folder.

Do not upload `check`, `bundle`, `obj`, `bin`, NuGet caches, or a full development workspace.

## Build from cached dependencies

To avoid repeated downloads:

- Set `SCRCPY_CACHE` to a folder containing the six upstream archives named by their URL basename.
- Pass `-Feed` pointing to a local NuGet directory containing version `10.0.16` of:
  - `Microsoft.NETCore.App.Runtime.win-x64`
  - `Microsoft.WindowsDesktop.App.Runtime.win-x64`
  - `Microsoft.AspNetCore.App.Runtime.win-x64`

By default, downloads go to `gui/obj/downloads` and NuGet restores into `gui/obj/nuget`. Only the core and desktop runtimes are shipped. If you change the .NET SDK version, update the pinned runtime version in `tools/dependencies.py` and the third-party notices accordingly.

## CI workflow

The GitHub Actions workflow runs on pull requests, pushes to `main`, and manual dispatches. Only non-PR runs retain test artifacts. Maintainers publish releases manually. The repository omits the upstream scrcpy release workflow.

## Source checks

Run preflight checks before committing or tagging:

```powershell
python -B tools/preflight.py
```

The script checks UTF-8 encoding, local references, version markers, common secret patterns and unexpected files. Review the clean checkout for private data before publishing. The build script also assembles and byte-checks a source snapshot.

The bundled Gradle wrapper JAR matches the original scrcpy commit and Gradle `6.3` wrapper checksum, with the distribution pinned to `9.6.0`. The Windows GUI build uses the official prebuilt Android server and does not invoke Gradle.

## Pre-release verification checklist

- Extract and launch on a Windows machine without a preinstalled .NET Desktop Runtime.
- Verify USB authorization, wireless discovery, reconnection, and protected-screen behavior.
- Test recording, live picture adjustments, Smart touch wheel gestures, window snapping, multi-DPI window moves, and both UI languages.
- Confirm archive SHA-256 checksums, third-party notices, device privacy in screenshots/logs, and that source and notice files accompany the binary release.

## Desktop diagnostics

Run `dotnet run --project gui/tests/MotionProbe -c Release` to verify window coordinates across two hidden processes. Windows handles dragging and snapping. Veyra uses WinEvent notifications to move the title bar, toolbar and lock overlay together in physical pixels. A timer checks their positions and recovers from missed events. Test transitions between displays with different scaling on physical monitors as well.

The wireless dialog uses `adb mdns services` to list connection endpoints and excludes pairing services. When the current device disappears from the list, Veyra checks again after delays of 350 ms and 850 ms. A running mirroring process keeps its session and Stop button. The lock indicator depends on the device reporting `KeyguardServiceDelegate` status.

The enhanced client applies picture adjustments to a YUV420P display copy after software decoding. Warmth is a relative adjustment. The Video color log entry lists FFmpeg identifiers for matrix, range, primaries and transfer function, in that order. The raw log includes the field names.
