@echo off
setlocal
cd /d "%~dp0"
title BotW-SavageWind-HybridTR - Beta Release
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0Publish-Project.ps1" -Mode Release -Version "v0.1.0-beta.3"
if errorlevel 1 (
  echo.
  echo Beta yayini tamamlanamadi. Yukaridaki aciklamayi kontrol edin.
) else (
  echo.
  echo Beta Release dogrulandi.
)
pause
endlocal
