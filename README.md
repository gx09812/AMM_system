# RAM Monitor — updated Auto / Manual cleanup

## Features
- Top-right cleanup mode selector: Automatic or Manual.
- One **Clean up now** button for an immediate manual cleanup.
- Automatic mode checks physical RAM every 5 seconds.
- Three editable thresholds: Low (default 40%), Medium (default 50%), High (default 60%).
- Select Low / Medium / High profile to choose the active automatic threshold.
- Automatic cleanup runs once when RAM usage reaches the selected threshold, and rearms after usage falls at least 5 percentage points below it.
- RAMMap is invoked directly from C# using `RAMMap.exe -Ew`; no PowerShell.
- Total, used, available RAM and top 10 processes.
- EULA is not silently accepted. User must accept in RAMMap and confirm in the app for the current session.

## RAMMap architecture note
The uploaded RAMMap.exe is x86 (32-bit). This project packages that exact executable and uses it for both x64 and x86 app builds. It is not a separate x64 RAMMap binary.

## Build (from this folder)
```cmd
dotnet publish .\RAMMonitor.csproj -c Release -r win-x64 --self-contained true -p:PlatformTarget=x64 -o .\publish\x64
dotnet publish .\RAMMonitor.csproj -c Release -r win-x86 --self-contained true -p:PlatformTarget=x86 -o .\publish\x86
```

The app manifest requests administrator privileges, so Windows displays the normal UAC consent prompt. This source has not been built or runtime-tested in this environment; compile and test it on the target Windows machine before packaging.


## Icon and MSI installers

`Resources\RAMMonitor.ico` is used for the WPF executable and installer shortcuts. WiX source is in `Installer\x64` and `Installer\x86`.

On Windows 10/11 with .NET 8 SDK and WiX Toolset v7 installed, run `Installer\Build-x64.cmd`, `Installer\Build-x86.cmd`, or `Installer\Build-All.cmd`. Install WiX extensions with `wix extension add WixToolset.UI.wixext` and `wix extension add WixToolset.Util.wixext`. Review and accept the WiX v7 OSMF EULA if prompted.

The MSI sources create Desktop and Start Menu shortcuts and offer a checked-by-default Launch RAM Monitor option on the Finish page. The app requests administrator privileges, so Windows shows UAC when it launches. `Installer\License\License.rtf` is a starter template; replace it with approved terms before release. RAMMap has a separate Sysinternals EULA; confirm redistribution rights before sharing a bundled installer.

MSI binaries are not prebuilt here; build and test them on Windows.
"# AMM_system" 
