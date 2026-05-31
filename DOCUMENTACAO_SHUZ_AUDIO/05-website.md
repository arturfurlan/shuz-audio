# 05 - Website

## Objetivo

O website em `website/` funciona como pagina institucional e ponto de download do instalador Windows.

## Estrutura

- `website/index.html`
  - hero com mensagem do produto
  - preview visual de boost via slider
  - secoes de recursos com screenshots
  - botoes de download para `installer/SHUZ_AUDIO_Setup.exe`
- `website/styles.css`
  - layout responsivo desktop/mobile
  - identidade visual escura/ciano
  - fontes locais SF Pro Display
- `website/script.js`
  - simulacao visual do slider (% e dB)
  - internacionalizacao PT/EN via dicionario local
  - persistencia de idioma em `localStorage`
  - efeito tilt em cards de imagem

## Caracteristicas

- Site estatico (sem backend).
- Conteudo biligue (PT/EN).
- Link direto para o instalador empacotado.
- Nao ha envio de dados para servidor dentro do JS atual.

