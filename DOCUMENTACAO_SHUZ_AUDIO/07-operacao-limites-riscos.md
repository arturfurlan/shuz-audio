# 07 - Operacao, Limites e Riscos

## Operacao real de boost

Sem Equalizer APO:

- O app aumenta master para 100%.
- Reescala volumes por sessao.
- Existe limite tecnico da API de sessoes do Windows:
  - Nao ultrapassa 100% por sessao.

Com Equalizer APO ativo:

- O app escreve `Preamp` em dB no arquivo de config do APO.
- Isso permite ganho efetivo acima de 100% no pipeline do APO.

## Permissoes e ambiente

- Pode exigir execucao como administrador para algumas operacoes no APO.
- Dependente de endpoint de audio padrao do Windows.
- Se arquivos de config estiverem bloqueados, ha retry de escrita.

## Riscos tecnicos observados

- Captura de sessoes depende de identificador/processo disponivel.
- Sessoes novas entram durante execucao e sao tratadas via timer.
- Possivel distorcao/clipping em boosts altos, especialmente com preamp elevado.
- Projeto contem strings com possivel problema de encoding em alguns arquivos de texto.

## Recomendacoes de uso

- Comecar em niveis moderados (`150%` a `200%`).
- Monitorar distorcao em conteudos mais comprimidos.
- Usar APO corretamente configurado para objetivo de ganho acima de 100%.

