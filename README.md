# Shuz Audio

Shuz Audio is a Windows desktop app for system audio amplification and quick volume control. It is built with WPF on .NET 8 and uses NAudio for audio integration.

## Features

- Real-time audio boost control
- Compact tray popup
- Equalizer APO integration helpers
- Portuguese and English localization strings
- Windows installer script for distribution builds

## Requirements

- Windows
- .NET 8 SDK

## Development

Restore dependencies:

```powershell
dotnet restore
```

Build the app:

```powershell
dotnet build
```

Run locally:

```powershell
dotnet run
```

Create a self-contained Windows build:

```powershell
dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true
```

## Project Files

- `VelocivoSoundBooster.sln` - Visual Studio solution
- `VelocivoSoundBooster.csproj` - .NET/WPF project file
- `MainWindow.xaml` / `MainWindow.xaml.cs` - main app UI and logic
- `AudioBooster.cs` - audio boost behavior
- `EqualizerAPOController.cs` - Equalizer APO integration
- `TrayPopupWindow.xaml` / `TrayPopupWindow.xaml.cs` - tray popup UI
- `installer.iss` - Inno Setup installer script

## Open Source Status

This repository is being prepared for public release. Before publishing, choose and add a license file, such as MIT, Apache-2.0, GPL-3.0, or another license that matches how you want others to use Shuz Audio.
