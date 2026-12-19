@echo off
setlocal
cd /d "%~dp0"
title BotW-SavageWind-HybridTR - One Click Publish
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0Publish-Project.ps1" -Mode All -Version "v0.1.0-beta.5"
if errorlevel 1 (
  echo.
  echo Yayin tamamlanamadi. Yukaridaki aciklamayi kontrol edin.
) else (
  echo.
  echo GitHub Beta yayini tamamlandi.
)
pause
endlocal
