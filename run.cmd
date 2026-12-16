@echo off
cd /d "%~dp0"
echo MoyuFlow http://127.0.0.1:5180/
dotnet run --project src/MoyuFlow.Server --no-launch-profile
if errorlevel 1 pause
