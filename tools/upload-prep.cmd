@echo off
rem Pre-upload helper: copies the Workshop description to the clipboard and opens the needed folders.
setlocal
set "ROOT=%~dp0.."
powershell.exe -NoProfile -ExecutionPolicy Bypass -Command "Set-Clipboard -Value ([System.IO.File]::ReadAllText('%~dp0..\docs\workshop-description.txt', [System.Text.Encoding]::UTF8))"
if errorlevel 1 (
  echo [WARN] Could not copy description to clipboard. Open docs\workshop-description.txt manually.
) else (
  echo [OK] Workshop description copied to clipboard. Paste it into the game's Description box.
)
echo.
echo Fill in the Upload Mod form in Oxygen Not Included:
echo   Mod name    : Oxygen Not Included: Colony Task List (bilingual title, see README)
echo   Description : already in your clipboard
echo   Preview     : %~dp0..\preview.png   (1600x900)
echo   Version     : 1.0.7
echo   Visibility  : Public
echo.
set "CONTENT=%~dp0..\..\TaskListMod\v1.0.7\build\ColonyTaskList"
if exist "%CONTENT%\ColonyTaskList.dll" (
  echo   Content dir : %CONTENT%
  start "" explorer "%CONTENT%"
) else (
  echo   Content dir : run Build.cmd in the repo root first, then use build\ColonyTaskList
)
start "" explorer "%~dp0.."
exit /b 0
