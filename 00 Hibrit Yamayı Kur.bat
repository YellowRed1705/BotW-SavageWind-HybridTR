@echo off
setlocal
title BotW Savage Wind - Hibrit Turkce Yama

set "APP=%~dp0HybridTR\HybridTR.Server.exe"

if not exist "%APP%" (
    echo.
    echo Hibrit Yama uygulama dosyalari bulunamadi.
    echo Lutfen ZIP dosyasini tum icerigiyle ayni klasore cikartin.
    echo.
    pause
    exit /b 1
)

start "" "%APP%"
endlocal
