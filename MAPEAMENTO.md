# 30XX — Mapeamento (fase 1: levantamento)

Análise feita com o jogo aberto (30XX **1.4.1**, Steam, PID 27568), modo **Standard**, personagem Nina.
Scripts usados estão em [`scripts/`](scripts) (Python 3.11 + `numpy` + `capstone`, só leitura de memória).

## 1. Jogo / processo

- Executável: `<biblioteca da Steam>\steamapps\common\30XX\30XX.exe` (10 MB em disco, 78 MB mapeado; o resto é `.bss`).
- **Engine própria em C++ (MSVC x64)**: D3D9/D3D11, Box2D (física), Spine (animação), FMOD (som), Steamworks, boost.asio, rapidxml. Caminho de build no binário: `C:\30xx-git\30xx-exile\...`.
- **Não é Unity/IL2CPP**: não existe `global-metadata.dat` nem Il2CppDumper. Não há nomes de campos.
- **Mas há RTTI**: 394 nomes de classe (`.?AV...@@`) e **289 vtables** resolvidas. Isso permite achar qualquer objeto do jogo na heap pela vtable (equivalente ao "achar a classe" do trainer do Vampire Survivors). Script: `scripts/rtti_vt.py` → `scripts/scan_inst.py`.
- Classes relevantes: `sPlayer`, `sUnit`, `sObj`, `sBullet`, `Pickup`, `Chest`, `Machine`, `MachineChallenge`, `ShopTeleporter`, `TokenMachine`, `SlotMachine`, `Familiar`, `ChoiceBall`, `Revive`, `FightShrine`, `CombatGate`, `MinibossGate`, `BossGate`, `DeltaMiniboss`, inimigos (`DVPatroller`, `LaserSnake`, `Turret`...) e chefes (`BossCyber`, `BossEllie`, `BossHoot`...).
- Ainda existe `editor/Editor30XX.exe` + `data.win` (editor de fases em GameMaker; não é o jogo).

## 2. Dados estáticos em disco (legíveis direto)

| Arquivo | Conteúdo |
|---|---|
| `data/c.bin` | **Catálogo de itens**: 937 entradas, texto `|`-separado, 34 colunas: `id`, nome, descrição curta/longa em 11 idiomas (**inclui português**) |
| `data/txt.bin`, `dia.bin`, `suppl.bin`, `suppl_short.bin`, `tip.bin`, `sku.bin` | Textos da interface, diálogos, dicas, todos multilíngues |
| `data/misc/spawn_chances.json` | **Chances de eventos por fase (moddável, documentado pelos devs)**: `shop` 50, `trader` 50, `gauntlet` 25, `delta_start` 40, `delta_miniboss` 35, `proto_mult`, baús/máquinas |
| `data/scripts/*.ssc` | Cenas/diálogos (texto) |
| `tmx/**` | Mapas das fases (formato Tiled) |
| `img/Icons/seq/**` | **657 ícones PNG** (itens, armas, cores, augs de poder, protótipos, moedas). 153 itens do catálogo casam direto pelo nome (`scripts/icons3.py`); o resto precisa da tabela item→ícone do executável |

## 3. Saves

- `Documentos\30XX\` (no seu caso `E:\OneDrive\Documentos\30XX`), sincronizado pela Steam Cloud (app 1029210).
- `30XXv002.sav` (3100 bytes): binário **big-endian**, quase todo bitfields de desbloqueio. `30xx.run`/`30xx.rnx`: partida em andamento (`.rnx` tem verificação). `20xxv90.stat`: estatísticas. `.cmp`/`.exl`: modos extras.
- Editar save é possível, mas a memória é o caminho mais seguro para o trainer.

## 4. Memória: validado ao vivo

Endereços relativos a `30XX.exe` (a base muda a cada execução por ASLR; os offsets não).

**Jogador**: ponteiro estático `30XX.exe+0xA79BE0` → objeto `sPlayer` (vtable `30XX.exe+0x8B98A0`). O slot seguinte (`+0xA79BE8`) também é um ponteiro, provavelmente o P2/co-op (a confirmar).

| Campo (`sPlayer`) | Offset | Tipo | Validação |
|---|---|---|---|
| Nome do personagem | +0xA0 | char[] | `"NINA"` |
| HP máximo | +0x1B8 | int ×100 | 16000 = 160 |
| **HP atual** | +0x1C0 | int ×100 | 2000 = **20/160 na tela** ✔ |
| Energia (provável) | +0x1C8 | int ×100 | 16000 = 160/160 (confirmar gastando energia) |
| Outros máximos | +0x1F0..+0x200 | int ×100 | 16000 (confirmar) |
| Posição X/Y | +0x340 / +0x344 | float | muda ao andar ✔ |

**Globais** (meta-progressão):

| Endereço | Valor | Validação |
|---|---|---|
| `+0xA7A268` | **Memoria** (moeda permanente) | 927984 → 927685 → 927535 acompanhando as compras na Next-Run Shop ✔ |
| `+0xA7A260` | 1000071 (2ª moeda/contador exibido no HQ; a identificar) | — |
| `+0xA7A264` | 999999 (teto) | — |

**Tabela de itens do executável**: o código de inicialização (`+0x400000..+0x40C000`) preenche um `std::map<string,int>` em `+0x4D89070` com `id interno ↔ nome`. Já extraí **473 pares** (`scripts/itemids.py`), ex.: `thrift`=446, `volunteer`=468, `multirifle`=150. O restante (vida, energia, nuts, augs base) está em outra função a localizar.

**Objetos vivos numa fase** (vistos ao entrar em Deepverse): `Chest` ×5, `Machine` ×5, `MachineChallenge` ×3, `ShopTeleporter` ×2, `Familiar` ×2, `ChoiceBall` ×2, `Pickup`, `sBullet`, inimigos e `BossCyber`. Todos localizáveis pela vtable.

## 4.1 Sessão guiada (validado ao vivo)

**Nuts da partida — ofuscados.** Não existem como valor simples na memória. O código do HUD (`30XX.exe+0x510CFC..0x510D46`, chamando a função de desenho em `+0xDC5D0`) calcula:

```
nuts = *(int*)(30XX.exe+0x4B6A2E8) - *(int*)(30XX.exe+0x4B6A2DC)
```

Validado: 1952 − 1902 = **50** = HUD. (Provavelmente "nuts ganhos" − "nuts gastos". Para editar, mexer só no primeiro valor.)
No mesmo trecho, o HUD lê a Memoria de `+0xA7A268` (ou `+0xA7A264` quando `[+0xA7A214] == 5`, outro modo).

**Tabela de IDs**: ampliada para **730 itens** varrendo `+0x403000..+0x412000` (inclui as "curses"/protótipos, ex.: Market Fluctuations = 762). IDs 0–13 (vida, energia, nuts, augs base) são registrados de outra forma.

**Oferta "Select an Aug!" (baú/ChoiceBall)** — `std::vector<int>` **estático** em `30XX.exe+0x4B679A0` (`first`, `+8 last`, `+0x10 end`). Enquanto a tela está aberta, `last-first = 12` (3 IDs). Validado com 2 ofertas: `[891, 866, 675]` = Zookeeper's Phalanx / Oxjack's Guile / High Velocity e `[119, 444, 420]` = Sniper Beam / Armorative Plating / Scrapmetal Scavenger. Ao fechar, `last = first` (os dados antigos ficam). `+0x4B679D8` aponta para a `ChoiceBall` em foco.

**Loja da fase** (bolhas com preço): cada item é um objeto `ChoiceBall` (achado pela vtable). `ChoiceBall+0xC4` = ID do item. O preço não está como inteiro simples (provavelmente é calculado).

**Inventário do jogador** (`sPlayer`):

| Offset | Tipo | Conteúdo |
|---|---|---|
| +0x20E0 | `std::vector<int>` | **Augs**: IDs, repetidos por pilha (ex.: Scrap ×9 = 9 entradas). Capacidade 28 |
| +0x20F8 | `std::vector<int>` | Cópia da lista de augs |
| +0x2110 | `std::vector<struct 104 bytes>` | **Cores** (4/18 ✔: Oxjack's Guile, Zookeeper's Phalanx, ninadump, tankhead); struct = `{id, flag, -1, ...}` |
| +0x2128 | idem | Segunda lista de cores (estado) |

Como as pilhas são entradas repetidas no vetor, o "multiplier" é um contador de cópias extras (abaixo).

**Multiplier (Triplicate Spirits, ID 737)** — ✔ validado por escrita: `sPlayer+0x83C` (int) = **cópias extras** do próximo aug acumulável. Pegar o Triplicate Spirits põe 2 ali; no próximo aug entram 1 + 2 = 3 entradas no vetor `+0x20E0` e o contador volta a 0. `sPlayer+0x1FE4` é uma cópia (também vai 2 → 0), mas escrever só no `+0x83C` basta. Teste: escrevi 2 e o próximo Thrift Actuator veio ×3.

**Gatinho ("CONSUME THE VOID")** — usa o **mesmo vetor de oferta** `+0x4B679A0`. Ex.: `[114 bouncebeam, 869 tankhead, 762 Market Fluctuations]`. Escrever no vetor com a tela aberta **muda o item recebido** (troquei para 737 e veio Triplicate Spirits), mas **não** a tela, que é montada ao abrir. O trainer deve escrever no momento em que o vetor é preenchido (`last > first`) ou aceitar que a tela fique desatualizada.

**Itens soltos no mapa (`Pickup`)** — `Pickup+0x1B0` = ID do aug (com `Pickup+0x154 = 536`, tipo "aug"). ✔ Trocar o valor muda **na hora** o ícone, o nome e a descrição na tela, e o item recebido (Regenerative Plating → Thrift Actuator). É o caminho para **"criar itens"**: transformar um pickup existente em qualquer ID. Gerar um pickup do zero exige chamar a função de spawn do jogo (injeção de código), o que fica para uma fase posterior.

**Desafio "BONUS" (MachineChallenge)** — bloco estático lido pelo HUD do desafio (`30XX.exe+0xDD9C0..0xDEB60`, objeto em `+0x4DAC540`). Observado em 2 desafios (ambos concluídos com sucesso):

| Offset | Tipo | Desafio 1 ("PLAY SAFE ≤5") | Desafio 2 | Significado |
|---|---|---|---|---|
| +0x4DACFD0 | double | 2.0 | 0.0 | **tipo do desafio** (2 = `od_avoiddamage`/PLAY SAFE) |
| +0x4DACFD8 | double | 5.0 | 3.0 | **meta/limite** do desafio |
| +0x4DACFE4 | byte | — | 1 durante, 0 ao terminar | **desafio ativo** |
| +0x4DACFE5 | byte | 1 | 0 → 1 ao concluir | **bônus conquistado** |
| +0x4DAD038 | double | 55.14 | 24.34 | **tempo** gasto (gravado ao terminar) |
| +0x4DAD040 / +0x4DAD044 | int, int | 5, 5 | 1, 1 | resultado gravado ao terminar (a confirmar) |

O contador ao vivo (ex.: "DAMAGE TAKEN: n") **não** fica nesse bloco, porque os valores só mudaram no início e no fim. Ele deve estar no `MachineChallenge` ativo ou ser calculado. Textos: `od_avoiddamage` (PLAY SAFE), `rnsdamagetaken` (DAMAGE TAKEN), `BONUS TIMER:`, `BONUS ACHIEVED!`, `BONUS FAILED:`, e `challengename_*` (zookeeper, itsame, speeddemon...).
Para o trainer, o útil já está aqui: mostrar o tipo e a meta, mostrar se o desafio está ativo e **forçar sucesso** (testar `+0x4DACFE5 = 1`).

**Bosses** — usam o mesmo layout de unidade do jogador: `+0xA0` nome, `+0x1B8` vida máxima ×100, `+0x1C0` vida atual ×100. Lido ao vivo: `BossZen` "ZEN" com 171500/180000 (1715/1800) durante a luta. Acha-se pela vtable da classe `Boss*` (BossZen, BossClock, BossCyber, BossEcho...). Serve para mostrar a barra de vida do boss e oferecer "matar boss" (escrever `+0x1C0 = 0`, ainda não testado).

**Endereços estáticos** (jogador `+0xA79BE0`, nuts, Memoria, oferta) ✔ continuam valendo após reiniciar o jogo (só a base muda por ASLR).

**Next-Run Shop (mercador)**: os 5 itens **não** estão na memória como IDs (`int` LE/BE, `short`), índice do `c.bin`, string ou preço. A hipótese mais forte é que a loja guarda só uma **semente** e regera a lista ao abrir ("Items refresh after clearing Level 1"). Próximo passo: achar o código pelo texto `ms...`/`Next-Run Shop` e ver de onde vem a lista.

## 4.2 Personagem, trocas e entrega de itens (validado ao vivo)

| O quê | Endereço | Tipo | Como foi validado |
|---|---|---|---|
| Trocas de item ("rerolls", `pm_rerolls`) | `30XX.exe+0xA7C530` | int | valia 6 e 4 exatamente quando o HUD mostrava 6 e 4; o tratador de pickup (`+0x4AFA60`) só permite trocar se for > 0 |
| Força (ícone punho) | `sPlayer+0x628` | int64 | escrevi 2 → menu de pausa mostrou +2 |
| Poder (ícone raio) | `sPlayer+0x658` | int64 | escrevi 3 → menu de pausa mostrou +3 (achado no código do item que soma em todos os atributos, `+0x4B276E`) |
| Velocidade (ícone seta) | `sPlayer+0x610` | int64 | Speed Juicer soma +2; menu mostrou +4 |
| Pulo (ícone seta para cima) | `sPlayer+0x620` | int64 | escrevi 1 → menu mostrou +1 |

`sPlayer+0x8C8` **não** é o contador de trocas da partida: o Secret Dice grava 99 nele ("começa com 99 rerolls"), mas o HUD não acompanha.

**Entregar um item pela rotina do jogo** (botão "Adicionar" do trainer):

1. `30XX.exe+0x4B1610` `AplicarItem(sPlayer*, id, 0)`: aplica o efeito (switch gigante de 0x4B1610 a 0x4B82D8).
2. `30XX.exe+0x4CA010` `GuardarItem(sPlayer*, id, tipo, 0, -1, int*, 0, 0, 0, -1, vector*, bloco*)`: coloca na lista de augs (`+0x20E0`) ou de cores (`+0x2110`). São os argumentos que o tratador de pickup (`+0x4AF060`) usa para cada cópia extra.
   - Tipo vem da mesma tabela de `+0x417C96`: 1 = aug, 8 = core (canhões `pickup_*beam` e peças de armadura), 2 = power/arma.
3. As chamadas rodam na thread do jogo por um desvio em `30XX.exe+0x50D8A0` (função que monta o HUD a cada quadro).
   - Bytes originais: `48 8B C4 48 89 58 08`.
   - O primeiro ponto testado (`+0x54C8B0`) não roda durante o jogo.
   - O desvio aceita até 12 argumentos.
   - Ao fechar o trainer, os bytes originais voltam.
4. Testado ao vivo com Speed Juicer (aug, +2 de velocidade) e Rocket Beam (core): os dois entraram na lista e o jogo seguiu normal.

## 4.3 Build completa e itens perigosos

- O desvio aceita **repetições**: a mesma chamada N vezes no mesmo quadro (o rascunho é zerado antes de cada uma). A entrega em lote usa 50 por quadro.
- **Cores não acumulam**: a tela do jogo mostra cada core sem "×N" e tem limite ("CORES 18/18"). A build entrega 1 de cada peça de armadura e 5 de cada beam (o Beam Enthusiast aproveita até 5).
- **Armas primárias da Nina (IDs 14–26)** ficam fora: pegar uma troca a arma atual.
- **Itens sem descrição ("~") podem fechar o jogo.** Em 17/12/2026 a build parou no item 116 de 293: o jogo fechou entregando os Harvesters (524–528, provavelmente o Orb Enthusiast 528) ×50. Agora a build ignora todo item sem descrição.
- Regras de exclusão e de "só 1 unidade" (velocidade, efeitos que dobram): `Game/BuildPlanner.cs`.
- A build corrigida rodou inteira sem fechar o jogo (9167 augs), mas deixou velocidade +1665 e pulo +1875 (Contractor Plus/Omega ×50 somam em todos os atributos). Agora ela guarda velocidade e pulo antes e devolve no fim.
- Sucata = aug Scrapbits (ID 695), guardado como N cópias nas duas listas (`+0x20E0` e o espelho `+0x20F8`). Para diminuir, o trainer tira cópias das duas listas com o jogo pausado.
- Tokens do cassino: "token" é um tipo de item no chão (o jogo o registra com tipo 8), mas o contador ainda não foi achado. Há uma foto da memória tirada com 2 tokens (rr.py); falta comparar depois de usar um.

## 5. Ainda não mapeado

- ~~Nuts da partida~~ → resolvido na seção 4.1 (ofuscado como diferença de dois inteiros).
- **Energia**: `+0x1C8` ainda não confirmado (o valor ficou cheio durante a sessão).
- **Timer da fase** (contagem regressiva): achei o float, mas ele está num bloco sem vtable e ainda sem ponteiro estável.
- **Next-Run Shop (mercador de 5 itens)**: ver seção 4.1 (provável semente + geração na hora).
- ~~Gatinho~~ → mesmo vetor de oferta (seção 4.1). **Desafio**: candidatos em `+0x4DACFD0..+0x4DAD044` (seção 4.1), falta validar ao vivo.
- ~~Contador do Triplicate Spirits~~ → `sPlayer+0x83C` (seção 4.1).
- ~~Atributos do menu de pausa e trocas de item~~ → seção 4.2. O "7" ao lado da Memoria no menu de pausa é a quantidade de Scrapbits, que é um aug comum: a pilha ×7 aparece no inventário e se ajusta com "Adicionar".

## 6. O que dá para construir (mesma base do trainer do Vampire Survivors)

Mesmo stack: **C# / .NET 10 / WPF / MahApps.Metro / MVVM**, camadas `Memory/` (kernel32), `Game/` (offsets, leitura, ações), `Features/` (loop de 50 ms), `Views/`. Diferença principal: sem dump IL2CPP, a raiz é o **ponteiro estático + vtables do RTTI** em vez de `TypeInfo`.

| Aba | Recursos | Situação |
|---|---|---|
| Painel | Personagem, HP, energia, nuts, Memoria, posição, objetos na fase | HP/Memoria prontos |
| Jogador | Vida infinita, curar, energia infinita, nuts | HP e nuts prontos; energia a confirmar |
| Inventário | Ver/adicionar/remover augs (e pilhas), ver cores | Vetores prontos (`sPlayer+0x20E0`, `+0x2110`) |
| Escolhas | Ver e **trocar as 3 opções** de "Select an Aug!" e os itens das bolhas da loja da fase | Prontos (`+0x4B679A0`, `ChoiceBall+0xC4`) |
| Meta | Editar Memoria e as outras moedas | Memoria pronta |
| Itens | Catálogo com **ícone + nome + descrição em PT/EN** (todas as telas de seleção) | Catálogo e 153 ícones prontos |
| Mercador | Ver/configurar os 5 itens da Next-Run Shop | A investigar |
| Eventos | `spawn_chances.json`: forçar loja, trader, gauntlet, Delta | Pronto (arquivo oficial) |
| Mundo | Timer, inimigos/chefes, baús e máquinas da fase | Objetos prontos, campos a mapear |
