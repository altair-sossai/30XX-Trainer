namespace Trainer30XX.Game;

/// <summary>
/// Monta a "build completa" da Nina a partir do catálogo: tudo que ela pode usar, com a quantidade pedida,
/// tirando o que atrapalha. As regras vêm da leitura das descrições do jogo (MAPEAMENTO.md, seção 4.3).
/// </summary>
public static class BuildPlanner
{
    /// <summary>Augs que não entram: penalidades, trocas que tiram algo, conversões e itens que se transformam.</summary>
    private static readonly HashSet<int> ExcludedAugs =
    [
        413, // Forcemetal Shell: custa velocidade
        414, 415, 464, 490, 491, // XCALBER, Glass Cannon, Striking Feather, Utilifier, Vibrofocus: trocam atributos
        476, // World Slug: plataformas lentas
        479, // Nutspewer: item de teste ("should be invisible")
        487, // Kinetic Converter: reduz o dano
        508, // Core Luddite: só funciona sem cores
        516, 517, 518, 519, 520, // Overloader e multiplexadores: trocam vida/energia/ataque/poder por CP
        521, // Frail Glory: coroa que se perde
        524, 525, 526, 527, 528, // Harvesters sem descrição: entregar ×50 fechou o jogo (1.4.1)
        529, // Scrap Scrambler: dano passa a custar nuts
        534, 535, // Autotank gasto, Uncertain Blessing (aleatório)
        543, // Barbarian's Resolve: armadura vira vida
        544, 545, 546, // Juggernaut, Mind Palace, Fatal Fury: -ataque/-poder/-vida por unidade
        549, 551, // Burn for Glory (custa vida), Blood Price (compra com vida máxima)
        560, 561, 562, // gastam/convertem a sucata ou a armadura atual
        566, // Useless Garbage
        569, 735, 736, 737, // Doppelgel, Corogel, Friendogel (aleatórios), Triplicate Spirits (multiplica o próximo)
        572, // Antiquated Design: -50% de dano
        680, // Heavy Juice: +10 de energia por power, ×50 deixaria os powers inutilizáveis
        740, 745, 747, // item cortado, Decorative Plating (vida antes da armadura), ovo misterioso
    ];

    /// <summary>Augs que mexem na velocidade: só uma unidade (pedido: não exagerar na velocidade).</summary>
    private static readonly HashSet<int> SpeedAugs = [402, 457, 477, 492, 497, 539, 547, 633];

    /// <summary>Efeitos que não acumulam ou multiplicam (dobrar 50 vezes estoura): só uma unidade.</summary>
    private static readonly HashSet<int> SingleAugs =
    [
        445, 449, 451, 463, 467, 468, 469, 470, 475, 480, 481, 483, 498, 536, 537,
        573, // Charm: -20% nos preços; ×50 daria preço negativo
        677, 738, 741, 742, 743,
    ];

    /// <summary>Augs da faixa geral (400–748) que pertencem a outros personagens.</summary>
    private static bool IsOtherCharacter(ItemInfo item) =>
        item.Key.Contains("dally", StringComparison.Ordinal) || item.Key.StartsWith("delta_", StringComparison.Ordinal);

    /// <summary>
    /// Cores da Nina: modificadores de canhão (beams) e peças de armadura. As armas primárias (IDs 14–26) ficam de
    /// fora: pegar uma troca a arma atual, então entregar todas deixaria só a última.
    /// </summary>
    private static bool IsNinaCore(int id) => id is >= 109 and <= 122 or >= 865 and <= 898;

    /// <summary>Augments dos powers da Nina (Zen Mortar … Echo Shell, níveis 1 a 3).</summary>
    private static bool IsNinaPowerAugment(int id) => id is >= 917 and <= 946;

    private static bool IsBlessing(int id) => id is >= 750 and <= 759;

    /// <summary>
    /// <paramref name="count"/> vale para os augs acumuláveis. Cores não acumulam no jogo (a tela mostra cada um
    /// sem "×N" e tem limite de espaço), então entram uma vez cada — exceto os beams, que o Beam Enthusiast
    /// aproveita até 5 empilhados.
    /// </summary>
    public static IReadOnlyList<BuildEntry> NinaFullBuild(int count = 50, int coreCount = 1, int beamCount = 5)
    {
        var result = new List<BuildEntry>();
        foreach (var item in ItemCatalog.Selectable.OrderBy(i => i.Id))
        {
            // Sem descrição ("~") = item inacabado/cortado. Os Harvesters (524–528) fecharam o jogo ao serem entregues.
            if (!item.HasText || item.Name is "~" or "" || item.Description.Trim() is "~" or "") continue;
            var id = item.Id;
            var type = ItemGiver.PickupType(id);

            if (type == 1 && id is >= 400 and <= 748 && !ExcludedAugs.Contains(id) && !IsOtherCharacter(item))
                result.Add(new BuildEntry(item, SpeedAugs.Contains(id) || SingleAugs.Contains(id) ? 1 : count));
            else if (type == 8 && IsNinaCore(id))
                result.Add(new BuildEntry(item, id <= 122 ? beamCount : coreCount));
            else if (type == 1 && IsNinaPowerAugment(id))
                result.Add(new BuildEntry(item, 1));
            else if (type == 10 && IsBlessing(id))
                result.Add(new BuildEntry(item, 1));
        }
        return result;
    }
}
