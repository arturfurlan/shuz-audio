@echo off
title Velocivo Sound Booster - Build and Run

echo  ====================================
echo   Velocivo Sound Booster - Launcher
echo  ====================================
echo.

REM Check if .NET is installed
dotnet --version >nul 2>&1
if %ERRORLEVEL% NEQ 0 (
    echo [ERROR] .NET SDK not found!
    echo.
    echo Please install .NET SDK 8.0 from:
    echo https://dotnet.microsoft.com/download/dotnet/8.0
    echo.
    pause
    exit /b 1
)

echo [OK] .NET SDK found
echo.

echo [INFO] Restoring packages...
dotnet restore
if %ERRORLEVEL% NEQ 0 (
    echo [ERROR] Failed to restore packages
    pause
    exit /b 1
)

echo [OK] Packages restored
echo.

echo [INFO] Building project...
dotnet build -c Release
if %ERRORLEVEL% NEQ 0 (
    echo [ERROR] Build failed
    pause
    exit /b 1
)

echo [OK] Build successful
echo.

echo [INFO] Launching application...
echo.
dotnet run

pause
