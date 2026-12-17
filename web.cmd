@echo off
cd /d "%~dp0src\MoyuFlow.Web"
if not exist node_modules\.bin\vite.cmd (
  call npm.cmd ci
  if errorlevel 1 (
    pause
    exit /b 1
  )
)
call npm.cmd run dev -- --open
if errorlevel 1 pause
