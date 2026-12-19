@echo off
setlocal
cd /d "%~dp0"
powershell.exe -NoProfile -ExecutionPolicy RemoteSigned -File "%~dp0publish.ps1"
if errorlevel 1 (
  echo Publish failed.
  pause
  exit /b 1
)
echo Publish complete.
pause
