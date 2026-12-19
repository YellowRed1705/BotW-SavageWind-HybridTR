@echo off
setlocal
cd /d "%~dp0"
title BotW-SavageWind-HybridTR - One Click Fork and Beta Publish
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0Publish-Project.ps1" -Mode All -Version "v0.1.0-beta.1"
if errorlevel 1 (
  echo.
  echo Yayin tamamlanamadi. Yukaridaki aciklamayi kontrol edin.
) else (
  echo.
  echo Fork, kaynak aktarimi, EXE ve Beta Release islemleri tamamlandi.
)
pause
endlocal
