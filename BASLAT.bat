@echo off
title MEDEK Sinav ve Ogrenme Analizi
cd /d "%~dp0"

echo Veritabani (SQL Server LocalDB) baslatiliyor...
sqllocaldb start MSSQLLocalDB >nul 2>&1
if errorlevel 1 (
    echo.
    echo HATA: SQL Server LocalDB baslatilamadi.
    echo Visual Studio veya "SQL Server Express LocalDB" kurulu olmali.
    echo Kontrol icin: sqllocaldb info
    echo.
    pause
    exit /b 1
)

echo Sunucu baslatiliyor (http://localhost:5080)...
start "" "http://localhost:5080"
dotnet run --project src\Medek.Api --urls http://localhost:5080
pause
