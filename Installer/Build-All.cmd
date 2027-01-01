@echo off
call "%~dp0Build-x64.cmd"
if errorlevel 1 exit /b 1
call "%~dp0Build-x86.cmd"
if errorlevel 1 exit /b 1
echo Both MSI installers built.
