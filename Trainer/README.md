# 30XX Trainer

Trainer para o **30XX 1.4.1** (Steam), em C#/.NET 10, WPF e MahApps.Metro, no padrão MVVM. A estrutura é a mesma do trainer de Vampire Survivors. Os endereços e como cada um foi validado estão em [../MAPEAMENTO.md](../MAPEAMENTO.md).

## Compilar e rodar

```powershell
dotnet build Trainer\src\Trainer30XX -c Release
```

O executável fica em `src/Trainer30XX/bin/Release/net10.0-windows/Trainer30XX.exe`. Abra o jogo antes ou depois do trainer; a conexão é automática.

## O que faz

| Aba | Recursos |
|---|---|
| Painel | Vida, nuts, Memoria e trocas de item ao vivo; curar; definir nuts, Memoria e trocas; **atributos** (força, poder, velocidade, pulo); **vida infinita**; **nuts travados**; **trocas travadas** |
| Inventário | **Adicionar aug ou core** pela rotina do próprio jogo (efeito aplicado, como se tivesse pego); augs (com o tamanho da pilha) e cores, com ícone e nome em PT/EN; **multiplicador de augs** (todo aug acumulável vem ×N) e "só o próximo aug ×N" |
| Itens | Opções da tela "Select an Aug!" aberta (trocar cada uma); **oferta fixa** (troca as opções sempre que a tela abrir: baú, gatinho, prêmios); **augs soltos no mapa** (transformar em qualquer item) |
| Mundo | Desafio BONUS (tipo, meta, ativo, tempo) e vida dos bosses |
| Registro | Mensagens do trainer |

Nomes, descrições e ícones são lidos **da pasta do jogo instalado** (`data/c.bin` e `img/Icons/seq`), nada do jogo é copiado para o repositório. Os IDs internos (`Resources/itemids.json`) foram extraídos do executável com `scripts/itemids.py`.

## Limitações conhecidas

- Trocar uma opção com a tela de escolha **já aberta** muda o item recebido, mas a tela do jogo continua mostrando o original.
- Itens no mapa e bosses são achados varrendo o heap (~0,6 s), ao entrar na partida e a cada 5 s (dá para desligar). A lista pode incluir itens de história que estão escondidos na fase.
- Ainda não mapeados: energia, timer da fase, itens da Next-Run Shop e preço da loja da fase.

## Diagnóstico

- `Trainer30XX.exe --selftest relatorio.txt` conecta ao jogo, lê tudo, faz a busca no heap e testa as escritas reversíveis (nuts e cópias extras), devolvendo os valores originais.
- `Trainer30XX.exe --shots pasta` salva uma imagem de cada aba da janela do trainer.
