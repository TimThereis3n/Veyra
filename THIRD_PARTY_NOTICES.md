# Third-party software in the Windows x64 release

The Veyra Windows GUI and modifications are provided under Apache-2.0. Third-party components retain their own terms. Paths below refer to the extracted release.

* [scrcpy 5.2](https://github.com/Genymobile/scrcpy/releases/tag/v5.2), Genymobile, Romain Vimont and contributors. Apache-2.0. Includes upstream artwork, Android server, stock executable and a separately compiled modified client. See LICENSE, UPSTREAM.md and scrcpy-win64-v5.2/LICENSE.txt.
* [Android Platform-Tools 37.0.4](https://developer.android.com/tools/releases/platform-tools). Only adb.exe, AdbWinApi.dll and AdbWinUsbApi.dll are included. The Android Open Source Project publishes the [Windows USB API](https://android.googlesource.com/platform/development/+/master/host/windows/usb/api/AdbWinApi.cpp) and [WinUSB backend](https://android.googlesource.com/platform/development/+/master/host/windows/usb/winusb/AdbWinUsbApi.cpp) under Apache 2.0. See also [Android SDK terms, sections 3.4 and 3.5](https://developer.android.com/studio/terms). The three files' bytes are checked against Google's Windows archive. See licenses/Platform-Tools-NOTICE.txt for the complete upstream notices, including components outside this subset.
* Microsoft .NET and Windows Desktop runtime 10.0.16, MIT and third-party terms. See licenses/dotnet-LICENSE.TXT and licenses/dotnet-THIRD-PARTY-NOTICES.TXT.
* This software uses [FFmpeg 9.1](https://ffmpeg.org/) libraries under LGPL-2.1-or-later. See licenses/ffmpeg-COPYING.LGPLv2.1 and licenses/ffmpeg-LICENSE.md.
* [libusb 1.0.30](https://libusb.info/) is licensed under LGPL-2.1-or-later. See licenses/libusb-COPYING.
* [SDL 3.4.22](https://www.libsdl.org/) uses the zlib license, see licenses/sdl-LICENSE.txt. See licenses/dav1d-COPYING for dav1d 1.5.5 and licenses/zlib.txt for the zlib notice.
* Vector control symbols: Lucide and Feather notices included for attribution in licenses/lucide.txt. Veyra uses its own Fold icon and wordmark. The unmodified upstream CLI retains its original artwork.

## Library sources and replacement

The FFmpeg and libusb DLLs are copied unmodified from the official scrcpy Windows release. No local library patches. The exact upstream-pinned source archives for FFmpeg, libusb and dav1d are included under licenses/source. The corresponding upstream configure and build scripts are under licenses/source/deps. Use the [v5.2 release scripts](https://github.com/Genymobile/scrcpy/tree/v5.2/release) for the Windows cross-build environment. Source archive checksums are in the scripts and SHA256SUMS.

The native clients dynamically load FFmpeg and libusb. You may replace these DLLs with ABI-compatible builds in scrcpy-win64-v5.2. Modification for your own use and reverse engineering for debugging such modifications are permitted. The release checksums describe the original package and are not enforced at launch.
