@echo off
cd /d "%~dp0"
dotnet build MoyuFlow.sln
if errorlevel 1 (
  pause
  exit /b 1
)
