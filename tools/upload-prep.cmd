@echo off
rem Pre-upload helper: copies the Workshop description to the clipboard and opens the needed folders.
rem ONI uploads are done with the separate official tool "Oxygen Not Included Uploader" (Steam AppID 636750),
rem NOT from the in-game Mods menu and NOT from the Steam Workshop web page.
setlocal
set "ROOT=%~dp0.."
powershell.exe -NoProfile -ExecutionPolicy Bypass -Command "Set-Clipboard -Value ([System.IO.File]::ReadAllText('%~dp0..\docs\workshop-description.txt', [System.Text.Encoding]::UTF8))"
if errorlevel 1 (
  echo [WARN] Could not copy description to clipboard. Open docs\workshop-description.txt manually.
) else (
  echo [OK] Workshop description copied to clipboard. Paste it into the "Mod Description" box of the uploader tool.
)
echo.
echo One-time: install the official tool "Oxygen Not Included Uploader" (Steam: Library -^> filter Tools, search the name;
echo            or open Run and enter: steam://install/636750). Exit the game before uploading.
echo Launch it from Steam Library -^> Tools, click Add, then fill in:
echo   Mod Name        : see the table in docs\PUBLISH_GUIDE.md  (bilingual title)
echo   Mod Description : already in your clipboard
echo   Preview Image   : %~dp0..\preview.png   (1600x900; use preview-512.png if a square image is required)
echo   Version Number  : 1.0.7
echo   Share Type      : Public
echo.
set "CONTENT=%~dp0..\..\TaskListMod\v1.0.7\build\ColonyTaskList"
if exist "%CONTENT%\ColonyTaskList.dll" (
  echo   Content Folder  : %CONTENT%
  start "" explorer "%CONTENT%"
) else (
  echo   Content Folder  : run Build.cmd in the repo root first, then use build\ColonyTaskList
)
start "" explorer "%~dp0.."
exit /b 0
