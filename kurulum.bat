@echo off
setlocal
title BotW-SavageWind-HybridTR - Guncel Kurulum
echo.
echo ================================================================
echo   BotW-SavageWind-HybridTR
echo ================================================================
echo.
echo Bu dosya eski kaynak tabanli kurulum yontemine aittir.
echo Guncel kurulum icin tek dosyali resmi installer kullanilmalidir.
echo.
echo En son Beta surumu:
echo https://github.com/YellowRed1705/BotW-SavageWind-HybridTR/releases/latest
echo.
echo Installer dosyasi:
echo BotW-SavageWind-HybridTR-Setup.exe
echo.
echo Bu eski betik oyun dosyalarini veya mod ayarlarini degistirmez.
echo.
choice /C YN /N /M "Release sayfasini tarayicida acmak ister misiniz? [Y/N] "
if errorlevel 2 goto :end
start "" "https://github.com/YellowRed1705/BotW-SavageWind-HybridTR/releases/latest"
:end
endlocal
