@echo off
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0fetch-newest.ps1" -GoBack
if errorlevel 1 goto end
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0publish-site.ps1"
:end
pause
