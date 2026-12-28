@echo off
setlocal
echo Optional update for existing Maple Windhawk users.
echo This checks the current helper before asking Windows to replace it.
"%SystemRoot%\System32\WindowsPowerShell\v1.0\powershell.exe" -NoLogo -NoProfile -File "%~dp0Guide\Update-TaskbarSync.ps1" -FromRelease -Sha256 @HELPER_SHA256@
set "result=%ERRORLEVEL%"
pause
exit /b %result%
