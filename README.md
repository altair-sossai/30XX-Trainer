# 30XX Trainer

Trainer para o **30XX 1.4.1** (Steam, Windows), feito em C#/.NET 10 com WPF e MahApps.Metro. Lê e altera a memória do jogo em execução e, para entregar itens, usa as rotinas do próprio jogo.

## Destaques

- Atributos do personagem (força, poder, velocidade, pulo), vida, nuts, Memoria e trocas de item.
- Adicionar qualquer aug ou core com um clique, com o efeito aplicado, e uma **build completa** da Nina.
- Sucata do mercador, multiplicador de augs, oferta de augs fixa e transformação de itens no mapa.
- Vida dos bosses editável e modo "bosses fracos".
- Nomes e descrições em português e inglês, com os ícones do jogo instalado.

## Estrutura

| Pasta | Conteúdo |
|---|---|
| [Trainer/](Trainer/README.md) | O trainer: como compilar, o que cada aba faz e os cuidados |
| [MAPEAMENTO.md](MAPEAMENTO.md) | Todos os endereços e rotinas do jogo, e como cada um foi validado |
| [scripts/](scripts/) | Scripts Python usados no mapeamento (leitura de memória, varredura, desmontagem) |

## Começo rápido

```powershell
dotnet build Trainer\src\Trainer30XX -c Release
```

```powershell
.\Trainer\src\Trainer30XX\bin\Release\net10.0-windows\Trainer30XX.exe
```

Abra o jogo antes ou depois; o trainer conecta sozinho. Os scripts leem a pasta do jogo da variável de ambiente `GAME_30XX` (padrão: a instalação padrão da Steam).

## Aviso

Projeto pessoal, sem relação com a Batterystaple Games. Nenhum arquivo do jogo (texto, imagens ou executável) é distribuído aqui. Use por sua conta: alterar a memória pode fechar o jogo e estragar a run em andamento.
