@echo off
setlocal
cd /d "%~dp0.."
dotnet publish RAMMonitor.csproj -c Release -r win-x86 --self-contained true -p:PlatformTarget=x86 -o publish\x86
if errorlevel 1 exit /b 1
wix build Installer\x86\Package.wxs -arch x86 -ext WixToolset.UI.wixext -ext WixToolset.Util.wixext -d PublishDir="%CD%\publish\x86" -d LicenseFile="%CD%\Installer\License\License.rtf" -d ProjectDir="%CD%" -o RAMMonitor-Setup-x86.msi
if errorlevel 1 exit /b 1
echo Built RAMMonitor-Setup-x86.msi
