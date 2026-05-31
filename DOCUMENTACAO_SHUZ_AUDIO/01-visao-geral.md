# 01 - Visao Geral

## Objetivo do produto

SHUZ AUDIO e um aplicativo desktop para Windows focado em amplificacao de audio com interface simples, leitura em porcentagem e dB, e suporte opcional a ganho real via Equalizer APO.

## Stack principal

- Linguagem: C#
- Plataforma: .NET 8 (`net8.0-windows`)
- UI: WPF
- Audio: NAudio (`NAudio.CoreAudioApi`)
- Distribuicao: publish self-contained + Inno Setup
- Site: HTML/CSS/JS estatico

## Partes do projeto

- App desktop (nucleo): arquivos na raiz do repositorio.
- Website institucional/download: pasta `website/`.
- Instalador: `installer.iss` + artefatos em `publish/` e `installer_output/`.

## O que o app faz

- Permite ajustar boost de `100%` a `500%`.
- Mostra ganho estimado em dB.
- Ativa/desativa boost por botao.
- Detecta ambiente do Equalizer APO.
- Quando possivel, escreve configuracao de preamp no APO para ganho acima de 100%.

## O que o app nao faz

- Nao possui backend/API propria.
- Nao usa banco de dados local.
- Nao possui telemetria/rede no app desktop.

