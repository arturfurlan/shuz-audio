# 06 - Build, Publish e Instalador

## Projeto .NET

Arquivo: `VelocivoSoundBooster.csproj`

Configuracoes principais:

- `TargetFramework`: `net8.0-windows`
- `UseWPF`: `true`
- `PublishSingleFile`: `true`
- `SelfContained`: `true`
- `RuntimeIdentifier`: `win-x64`
- Dependencia NuGet: `NAudio 2.2.1`

## Build local

Opcoes:

- Script PowerShell: `build.ps1`
- Script Batch: `run.bat`
- Manual:
  - `dotnet restore`
  - `dotnet build`
  - `dotnet run`

## Publish

Comando base:

```powershell
dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true
```

Saida usada pelo instalador:

- `publish/SHUZ AUDIO.exe`
- `publish/SHUZ AUDIO.pdb`
- `publish/shuzaudio.png`
- `publish/shuzaudio-taskbar-2.png`

## Instalador (Inno Setup)

Arquivo: `installer.iss`

Comportamento:

- Instala em `Program Files\SHUZ AUDIO`.
- Requer privilegios de admin.
- Pode criar atalho na area de trabalho.
- Pode criar auto-start com Windows:
  - `HKCU\Software\Microsoft\Windows\CurrentVersion\Run`
- Gera setup em `installer_output/SHUZ_AUDIO_Setup.exe`.

