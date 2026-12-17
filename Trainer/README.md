# 30XX Trainer

Trainer para o **30XX 1.4.1** (Steam), em C#/.NET 10, WPF e MahApps.Metro, no padrão MVVM. A estrutura é a mesma do trainer de Vampire Survivors. Os endereços e como cada um foi validado estão em [../MAPEAMENTO.md](../MAPEAMENTO.md).

## Compilar e rodar

```powershell
dotnet build Trainer\src\Trainer30XX -c Release
```

O executável fica em `src/Trainer30XX/bin/Release/net10.0-windows/Trainer30XX.exe`. Abra o jogo antes ou depois do trainer; a conexão é automática. Os recursos feitos para o modo Standard com a Nina são o foco; os demais personagens e modos não foram testados.

## O que faz

### Painel

- Vida, nuts, Memoria e **trocas de item** (rerolls) ao vivo; curar; definir nuts, Memoria e trocas.
- **Atributos do personagem**: força, poder, velocidade e pulo (os números "+N" do menu de pausa), cada um com valor exato. Itens pegos depois continuam somando.
- Recursos ligáveis: **vida infinita**, **nuts travados**, **trocas travadas**.

### Inventário

- **Adicionar com um clique**: grade com os cores e augs que têm ícone. Clicar entrega o item na quantidade de "Cada clique". Cada ícone mostra quantos você já tem (×N), como no jogo. Tem busca por nome (PT ou EN), o filtro "Só os que tenho" e tooltip com a descrição.
- A entrega usa a **rotina do próprio jogo**: o item entra com o efeito aplicado, como se tivesse sido pego. Precisa estar numa fase, fora de menus.
- **Build completa (Nina)**: completa até ×N todos os augs úteis da Nina, 1 de cada core, beams ×5, blessings e augments de power.
  - Ficam de fora penalidades, trocas que tiram atributos, itens aleatórios, de outros personagens, as armas primárias e itens sem descrição.
  - Velocidade e pulo voltam ao valor de antes no fim.
  - As regras estão em `src/Trainer30XX/Game/BuildPlanner.cs`.
- **Sucata (Scrapbits)**: define o número exato da moeda do mercador, para mais ou para menos.
- **Multiplicador de augs** (todo aug acumulável vem ×N) e "só o próximo aug ×N".

### Itens

- Opções da tela "Select an Aug!" aberta: trocar cada uma.
- **Oferta fixa**: troca as opções sempre que a tela abrir (baú, gatinho, prêmios).
- **Augs soltos no mapa**: transformar em qualquer outro item; nome, ícone e efeito mudam na hora.

### Mundo

- Desafio BONUS (tipo, meta, ativo, tempo), só leitura.
- **Bosses**: vida ao vivo, com "Definir vida", "Deixar com 1" (o próximo golpe derruba) e "Vida cheia".
- **Bosses fracos**: mantém a vida de todo boss em no máximo X% da máxima.

### Registro

Mensagens do trainer.

## Como funciona a entrega de itens

O trainer instala um desvio na função do jogo que monta o HUD a cada quadro. Por ele, chama duas rotinas do próprio jogo: a que aplica o efeito do item e a que o guarda na lista de augs ou cores. As chamadas rodam na thread do jogo, em lotes de até 50 por quadro. Ao fechar o trainer, os bytes originais do jogo voltam. Detalhes em [MAPEAMENTO.md](../MAPEAMENTO.md), seções 4.2 e 4.3.

## Dados do jogo

Nomes, descrições e ícones são lidos **da pasta do jogo instalado** (`data/c.bin`, `img/Icons/seq` e `img/UI/menu_d`); nada do jogo é copiado para o repositório. Os IDs internos (`Resources/itemids.json`) foram extraídos do executável com `scripts/itemids.py`.

## Cuidados e limitações

- **Itens sem descrição podem fechar o jogo.** Entregar os Harvesters (IDs 524–528) ×50 fechou o jogo uma vez; a build ignora esses itens, mas a grade ainda permite adicioná-los à mão.
- Entregar muitos itens de uma vez pesa: a build completa entrega cerca de 9.000 unidades. Faça isso numa run que você não se importe de perder.
- Itens que somam em todos os atributos (Contractor Plus/Omega) disparam velocidade e pulo se adicionados à mão em grande quantidade. Ajuste pelo Painel.
- Trocar uma opção com a tela de escolha **já aberta** muda o item recebido, mas a tela do jogo continua mostrando o original.
- Itens no mapa e bosses são achados varrendo o heap (~0,6 s), ao entrar na partida e a cada 5 s (dá para desligar). A lista pode incluir itens de história escondidos na fase.
- Ainda não mapeados: tokens do cassino, energia, timer da fase, itens da Next-Run Shop e preços da loja.

## Diagnóstico

- `Trainer30XX.exe --selftest relatorio.txt`: conecta ao jogo, lê tudo, faz a busca no heap e testa as escritas reversíveis (nuts e cópias extras), devolvendo os valores originais.
- `Trainer30XX.exe --shots pasta`: salva uma imagem de cada aba da janela do trainer.
- `Trainer30XX.exe --build 50 plano.txt`: lista o plano da build completa sem aplicar (com `--apply`, aplica).
- `Trainer30XX.exe --give <id> <quantidade> relatorio.txt`: entrega um item e lista o que mudou no objeto do jogador.
- `Trainer30XX.exe --cave arquivo.bin`: grava o código de máquina do desvio, para conferir a montagem.
