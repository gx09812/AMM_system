# MSI installer notes

Build x64 or x86 from Windows CMD using the matching Build script. WiX Toolset v7 and UI/Util extensions are required.

The installer sources create a Desktop shortcut and Start Menu shortcut, show the RTF license page, and offer a Launch RAM Monitor checkbox on Finish. The app requires administrator privileges and displays the standard UAC prompt.

The included License.rtf is a starter template. Replace it with approved final license terms before release. RAMMap is Microsoft Sysinternals software with a separate EULA. Confirm redistribution rights before sharing an installer that bundles RAMMap.
