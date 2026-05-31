# 03 - Fluxo de Execucao

## 1. Startup

- `App.xaml` define `StartupUri="MainWindow.xaml"`.
- `MainWindow` instancia:
  - `AudioBooster`
  - `EqualizerAPOController`
  - timer de debounce do slider (`DispatcherTimer`, 200ms)
- UI e painel APO sao atualizados no carregamento.

## 2. Interacao do usuario no slider

- Evento `BoostSlider_ValueChanged`:
  - Atualiza texto `%`, dB e descricao visual.
  - Se boost ativo, agenda aplicacao com debounce.
- Tick do debounce:
  - Calcula nivel (`valor/100.0`).
  - Chama `AudioBooster.SetBoostLevel(level)`.
  - Se APO detectado, chama `EqualizerAPOController.SetBoostLevel(level)` em task.

## 2.1 Configuracao de inicializacao com Windows

- Ao abrir a janela, o app le o estado atual em `HKCU\Software\Microsoft\Windows\CurrentVersion\Run`.
- A checkbox "Iniciar com o Windows" reflete esse estado.
- Ao marcar:
  - grava o valor `SHUZ AUDIO` com o caminho do executavel atual.
- Ao desmarcar:
  - remove o valor `SHUZ AUDIO`.

## 3. Ativacao do boost

- Clique no botao chama `ToggleButton_Click`.
- Quando estava desligado:
  - Define nivel atual no `AudioBooster`.
  - `AudioBooster.Start()`.
  - Se APO disponivel:
    - `SetBoostLevel(level)`
    - `Start()` do `EqualizerAPOController`.
- UI muda para estado ativo.

## 4. Desativacao do boost

- Quando estava ligado:
  - `AudioBooster.Stop()`.
  - `EqualizerAPOController.Stop()` (task).
- UI volta para estado desativado.

## 5. Fechamento da janela

- `OnClosing` garante cleanup:
  - Para boost ativo.
  - Dispose de `AudioBooster` e `EqualizerAPOController`.
