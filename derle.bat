@echo off
chcp 65001 >nul
title USB Bicimlendirici - Derleyici

where dotnet >nul 2>nul
if %errorlevel% neq 0 (
    echo [HATA] .NET 8 SDK bulunamadi. Lutfen once .NET 8 SDK yukleyin.
    pause
    exit /b 1
)

echo Tek dosya EXE derleniyor...
dotnet publish "%~dp0FormatUSB.csproj" -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -o "%~dp0dist"

if exist "%~dp0dist\USBFormatter.exe" (
    echo [BASARILI] USBFormatter.exe hazir: %~dp0dist\USBFormatter.exe
) else (
    echo [HATA] Derleme sirasinda bir sorun olustu.
)
pause
