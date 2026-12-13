<p align="center">
  <img src="assets/smart-boost-banner.jpeg" width="100%" alt="OXP3 Smart Boost">
</p>

[한국어](README.md) · [English](README.en.md) · [日本語](README.ja.md) · [简体中文](README.zh-CN.md) · [Español](README.es.md) · **Português (BR)** · [Deutsch](README.de.md) · [Français](README.fr.md)

> **v0.6.4 · 2026-12-13**  
> O app aceita 8 idiomas e usa o idioma do Windows por padrão. Altere em configurações, no topo, feche o app por completo e abra-o novamente.

# OXP3 Smart Boost

Ativa o turbo da CPU ao abrir um jogo cadastrado. Quando o último jogo cadastrado fecha, o aplicativo desativa o turbo e restaura os limites de frequência que alterou.

**Windows 11 x64 · .NET Framework 4.8**  
**Somente ONEXPLAYER 3**. O X2 Mini com G3E também não é compatível. Os ajustes no Windows e no OneXConsole podem aumentar o consumo e a temperatura ou causar instabilidade.

> [!WARNING]
> **A instalação e o uso são de responsabilidade de quem instala o programa.** Ferramenta não oficial. Faça backup dos dados e das configurações antes de começar.

**[Baixar · v0.6.4 ZIP](https://github.com/ND091024/OXP3-Smart-Boost/raw/refs/heads/main/downloads/OXP3-Smart-Boost-v0.6.4.zip)** · [Guia completo · 한국어](README.txt)

## Primeiros passos

1. Antes de atualizar, feche os jogos, aguarde o estado OFF e saia da versão anterior. Extraia o ZIP e execute `OXP3Boost.exe`.
2. Adicione o EXE do jogo. Smart é o padrão. Escolha Full por jogo para remover os limites adicionais do aplicativo.
3. Para o controle térmico, ative os sensores do HWiNFO e Shared Memory Support. Confira CPU Package em `Frequência e diagnóstico`.

## Como funciona

O Smart limita os núcleos P / E + LP E a 3.000 / 2.000 MHz. A partir de 78 °C, reduz os limites para 2.800 / 1.800 MHz. Aos 75 °C ou menos, restaura os valores iniciais. Limites preexistentes mais baixos têm prioridade.

Sem sensor, o Smart começa com os limites padrão. Se perder o sinal, mantém os últimos limites. Fechar a janela mantém o monitoramento. Após uma falha, reabra o aplicativo e confira a restauração antes de excluir as configurações.

[TESTS](source/TESTS.txt) · [BUILD](source/build.cmd)
