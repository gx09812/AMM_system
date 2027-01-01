@echo off
setlocal
cd /d "%~dp0.."
dotnet publish RAMMonitor.csproj -c Release -r win-x64 --self-contained true -p:PlatformTarget=x64 -o publish\x64
if errorlevel 1 exit /b 1
wix build Installer\x64\Package.wxs -arch x64 -ext WixToolset.UI.wixext -ext WixToolset.Util.wixext -d PublishDir="%CD%\publish\x64" -d LicenseFile="%CD%\Installer\License\License.rtf" -d ProjectDir="%CD%" -o RAMMonitor-Setup-x64.msi
if errorlevel 1 exit /b 1
echo Built RAMMonitor-Setup-x64.msi
