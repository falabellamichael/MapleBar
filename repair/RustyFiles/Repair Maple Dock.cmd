@echo off
setlocal
set "PSModulePath=%SystemRoot%\System32\WindowsPowerShell\v1.0\Modules"
title Maple and RustyFiles theme repair
echo Checking live theme refresh and dock icons. Automatic updates will remain enabled.
echo Maple can download its matching 1.3.3 repair from GitHub. Other versions may need a local build.
echo Finish any file operations before confirming a restart.
echo.
"%SystemRoot%\System32\WindowsPowerShell\v1.0\powershell.exe" -NoLogo -NoProfile -File "%~dp0Repair-MapleDock.ps1" -Repair
set "result=%ERRORLEVEL%"
if not "%result%"=="0" echo Repair stopped. Check the message above before trying again.
echo.
if /i not "%~1"=="--no-pause" pause
exit /b %result%
