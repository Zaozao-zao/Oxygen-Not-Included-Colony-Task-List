@echo off
rem Colony Task List v1.0.7 build: compiles src\ and installs to Documents\Klei\OxygenNotIncluded\mods\Local\ColonyTaskList
setlocal
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0Build.ps1" %*
if errorlevel 1 (
  echo.
  echo [ColonyTaskList] Build failed. See messages above.
  exit /b 1
)
echo.
echo [ColonyTaskList] Build OK. Output: %~dp0build\ColonyTaskList
exit /b 0
