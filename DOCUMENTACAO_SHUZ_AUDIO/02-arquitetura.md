# 02 - Arquitetura

## Visao em camadas

1. Camada de UI (WPF)
- `MainWindow.xaml`
- `MainWindow.xaml.cs`

2. Camada de controle de audio local (Windows Sessions)
- `AudioBooster.cs`
- Usa NAudio para manipular volume master e sessoes por aplicativo.

3. Camada de integracao com Equalizer APO
- `EqualizerAPOController.cs`
- Detecta instalacao e escreve arquivos em `EqualizerAPO\config`.

4. Inicializacao do app
- `App.xaml`
- `App.xaml.cs`

5. Build e distribuicao
- `VelocivoSoundBooster.csproj`
- `build.ps1`, `run.bat`
- `installer.iss`

## Fluxo macro entre componentes

- Usuario move slider na UI.
- UI converte `%` em nivel (`1.0` a `5.0`) e em dB para exibicao.
- Se boost ativo:
  - Atualiza `AudioBooster`.
  - Atualiza `EqualizerAPOController` (quando config APO existe).
- Ao ativar:
  - `AudioBooster.Start()`
  - `EqualizerAPOController.Start()` (se disponivel)
- Ao desativar/fechar:
  - `AudioBooster.Stop()`
  - `EqualizerAPOController.Stop()`

## Dependencias externas

- Windows Core Audio Session API (via NAudio).
- Equalizer APO (opcional, instalado externamente pelo usuario).
- Inno Setup (para gerar instalador).

