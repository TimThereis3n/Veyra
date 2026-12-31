# Contributing to Veyra

Veyra is an independent Windows x64 derivative of scrcpy. You can submit reports in English or Simplified Chinese.

欢迎使用中文或英文反馈问题。请在提交前移除个人信息。

## Report a problem

Search existing issues first. Choose the bug form for reproducible failures and the feature form for a proposed workflow. Include the Veyra version, Windows version and display scaling, Android version, connection type and whether the bundled engine is in use. For disconnects, mention how long mirroring ran and whether ADB could still see the device.

Select **Logs → Copy sanitized log** (**Copy safe log** in beta.1) and review the text before sharing. Remove serial numbers, addresses, local paths, account details and private screen content. Never attach raw settings, ADB keys or pairing codes. For sensitive reports follow [SECURITY.md](SECURITY.md).

## Submit a change

1. Start from the default branch and keep one change per pull request. Discuss broad changes in an issue first.
2. Follow [the build guide](docs/building.md). Run the commands below from the source root with PowerShell 7.2 or later.
3. Add regression checks for behavior changes. For GUI work follow [DESIGN.md](DESIGN.md), update English and Simplified Chinese text, and check both themes, keyboard interaction and the narrow layout.
4. Explain what changed, which tests ran and which checks still need hardware. Use synthetic data for screenshots. Keep generated archives and local settings out of the change.

```powershell
python -B tools/preflight.py
pwsh -NoProfile -File ./build.ps1
```

The build checks native rendering and input, cross-process movement, the offline GUI and package integrity. The GUI tests use a simulated device. For changes to streaming, controls or recording, report the USB or Wi-Fi tests performed.

## Upstream and licensing

Retain copyright and license notices. Mark modifications to upstream files and update [UPSTREAM.md](UPSTREAM.md). Review redistribution terms before adding dependencies. Contributions are under the project's [Apache 2.0 license](LICENSE) unless explicitly agreed otherwise. Please follow the [code of conduct](CODE_OF_CONDUCT.md).
