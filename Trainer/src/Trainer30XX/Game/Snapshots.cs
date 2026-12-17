namespace Trainer30XX.Game;

/// <summary>Aug no inventário, com a quantidade da pilha.</summary>
public sealed record ItemStack(ItemInfo Item, int Count);

/// <summary>Item solto no mapa que pode ser transformado em outro.</summary>
public sealed record MapPickup(nint Address, ItemInfo Item);

public sealed record BossInfo(nint Address, string Class, string Name, double Hp, double MaxHp);

public sealed record ChallengeInfo(int Type, double Goal, bool Active, bool Achieved, double Time)
{
    public string TypeName => Type switch
    {
        2 => "PLAY SAFE — terminar levando pouco dano",
        _ => $"Tipo {Type} (ainda não identificado)",
    };
}

/// <summary>Os quatro atributos do menu de pausa e as trocas de item.</summary>
public sealed record CharacterStats(long Strength, long Power, long Speed, long Jump, int Rerolls)
{
    public static readonly CharacterStats Empty = new(0, 0, 0, 0, 0);
}

public enum CharacterStat { Strength, Power, Speed, Jump }

public sealed record GameSnapshot(
    bool InRun,
    string PlayerName,
    double Hp,
    double MaxHp,
    int Nuts,
    int Memoria,
    int ExtraCopies,
    IReadOnlyList<ItemStack> Augs,
    IReadOnlyList<ItemInfo> Cores,
    IReadOnlyList<ItemInfo> Offer,
    IReadOnlyList<MapPickup> Pickups,
    IReadOnlyList<BossInfo> Bosses,
    ChallengeInfo Challenge,
    CharacterStats Stats);
