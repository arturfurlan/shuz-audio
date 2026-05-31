# Build script for Velocivo Sound Booster
# Run this script after installing .NET SDK 8.0

Write-Host "🔊 Velocivo Sound Booster - Build Script" -ForegroundColor Cyan
Write-Host "=========================================" -ForegroundColor Cyan
Write-Host ""

# Check if .NET SDK is installed
Write-Host "🔍 Checking .NET SDK..." -ForegroundColor Yellow
$dotnetVersion = & dotnet --version 2>$null

if ($LASTEXITCODE -ne 0) {
    Write-Host "❌ .NET SDK not found!" -ForegroundColor Red
    Write-Host ""
    Write-Host "Please install .NET SDK 8.0 from:" -ForegroundColor Yellow
    Write-Host "https://dotnet.microsoft.com/download/dotnet/8.0" -ForegroundColor Cyan
    Write-Host ""
    Read-Host "Press Enter to exit"
    exit 1
}

Write-Host "✅ .NET SDK $dotnetVersion found" -ForegroundColor Green
Write-Host ""

# Restore packages
Write-Host "📦 Restoring NuGet packages..." -ForegroundColor Yellow
dotnet restore

if ($LASTEXITCODE -ne 0) {
    Write-Host "❌ Failed to restore packages" -ForegroundColor Red
    Read-Host "Press Enter to exit"
    exit 1
}

Write-Host "✅ Packages restored" -ForegroundColor Green
Write-Host ""

# Build project
Write-Host "🔨 Building project..." -ForegroundColor Yellow
dotnet build -c Release

if ($LASTEXITCODE -ne 0) {
    Write-Host "❌ Build failed" -ForegroundColor Red
    Read-Host "Press Enter to exit"
    exit 1
}

Write-Host "✅ Build successful!" -ForegroundColor Green
Write-Host ""

# Ask if user wants to run
Write-Host "🎯 Build completed successfully!" -ForegroundColor Cyan
Write-Host ""
$run = Read-Host "Do you want to run the application now? (Y/N)"

if ($run -eq "Y" -or $run -eq "y") {
    Write-Host ""
    Write-Host "🚀 Launching Velocivo Sound Booster..." -ForegroundColor Cyan
    dotnet run
} else {
    Write-Host ""
    Write-Host "To run the application later, use:" -ForegroundColor Yellow
    Write-Host "  dotnet run" -ForegroundColor Cyan
    Write-Host ""
    Write-Host "Or find the executable in:" -ForegroundColor Yellow
    Write-Host "  bin\Release\net8.0-windows\VelocivoSoundBooster.exe" -ForegroundColor Cyan
}

Write-Host ""
Read-Host "Press Enter to exit"
