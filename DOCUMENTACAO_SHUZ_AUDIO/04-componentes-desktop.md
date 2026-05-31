# 04 - Componentes Desktop

## `MainWindow.xaml` (UI)

Elementos principais:

- Janela custom sem borda padrao.
- Slider de boost (`100` a `500`).
- Leitura visual: `%`, `dB`, descricao de intensidade.
- Botao principal de ativacao/desativacao.
- Painel de status do Equalizer APO.
- Link externo para LinkedIn do autor.

## `MainWindow.xaml.cs` (orquestracao)

Responsabilidades:

- Inicializar componentes de audio/controladores.
- Tratar eventos da UI.
- Debounce para ajuste do slider.
- Gerenciar configuracao "Iniciar com o Windows" via Registro do usuario.
- Atualizar status visual (ativo/desativado).
- Abrir link de download/setup do APO quando necessario.
- Cleanup no fechamento.

Configuracao de startup:

- Chave: `HKCU\Software\Microsoft\Windows\CurrentVersion\Run`
- Valor: `SHUZ AUDIO`
- Quando habilitado na UI, grava o caminho do executavel atual.
- Quando desabilitado, remove o valor da chave.

## `AudioBooster.cs` (boost por sessoes Windows)

Como funciona:

- Inicializa endpoint de audio padrao (`Render`, `Multimedia`).
- Em `Start()`:
  - Salva volume master original.
  - Captura volumes originais das sessoes.
  - Seta master em `100%`.
  - Aplica boost nas sessoes.
  - Inicia timer de manutencao a cada `300ms`.
- Em `Stop()`:
  - Para timer.
  - Restaura volumes de sessoes.
  - Restaura master original.

Detalhes importantes:

- Mantem dicionario de volumes originais por sessao.
- Nao altera sessoes originalmente mutadas.
- O valor aplicado por sessao e limitado a `1.0` (100%).

## `EqualizerAPOController.cs` (integracao APO)

Como detecta APO:

- Tenta registro `HKLM\SOFTWARE\EqualizerAPO`.
- Se nao achar, tenta caminhos padrao em `Program Files`.
- Verifica:
  - existencia de `config\config.txt`
  - existencia de `EqualizerAPO.dll`
  - entrada de registro

Como aplica boost:

- Escreve `velocivo_boost.txt` com:
  - comentario de controle
  - `%` de boost
  - `Preamp: X dB`
- Injeta linha `Include: velocivo_boost.txt` no `config.txt` principal.

Como remove boost:

- Escreve estado desativado.
- Remove include do `config.txt`.
- Remove `velocivo_boost.txt`.

Protecoes:

- Lock de escrita para evitar concorrencia.
- Retry de leitura/escrita (3 tentativas).
- Rotina de limpeza para config legada corrompida.
