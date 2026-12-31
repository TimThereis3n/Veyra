# Upstream provenance

Base: [Genymobile/scrcpy v5.2](https://github.com/Genymobile/scrcpy/tree/ac19d5fc07d4fa6c14afd90c9f882952f7a5b59b), commit ac19d5fc07d4fa6c14afd90c9f882952f7a5b59b. Original README archived at docs/upstream-README.md in the source tree. Original license retained. No separate root NOTICE was present in the v5.2 archive.

* app/src/scrcpy.c integrates the GUI event loop and stream diagnostics.
* app/src/screen.c adjusts the displayed frame and requests redraws. The enhanced window loads Veyra.png.
* app/src/server.c uses a two-argument static assertion for compiler compatibility.
* doc/build.md uses HTTPS for MSYS2.
* app/src/gui_live.c, gui/, DESIGN.md, the packaging tools and GUI workflow are additions. Veyra.Mirror.exe uses SC_GUI and a Veyra Windows resource adapted from app/scrcpy-windows.rc. The Android server and stock scrcpy.exe come unchanged from the official archive.
* Root README, ignore rules and repository metadata have been adapted for this independent project.

Official archive SHA-256: f5f70ed1f7fa09577f1b6d79743623bfd52f325c5e4d3c37eec6771d8234e0fa. The release includes the original and enhanced clients side by side. For upgrades compare the changes above with the next upstream tag, refresh the dependency hashes and notices, then run a clean build and device tests.
## Veyra repository changes

Veyra maintains a separate changelog, contribution policy, issue forms and read-only Windows build workflow. The upstream funding configuration and release workflow are omitted. The original project's [history](https://github.com/Genymobile/scrcpy/blob/v5.2/CHANGELOG.md) and [sponsorship information](https://github.com/Genymobile/scrcpy#donate) belong to the upstream project.
