@echo off
setlocal
cd /d "%~dp0"
rem Use Windows PowerShell's own modules even when called from PowerShell 7.
set "PSModulePath="
powershell.exe -NoProfile -ExecutionPolicy RemoteSigned -File "%~dp0publish.ps1" -Edition Menu
if errorlevel 1 (
  echo Publish failed.
  pause
  exit /b 1
)
