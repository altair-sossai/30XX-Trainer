using CommunityToolkit.Mvvm.ComponentModel;
using Trainer30XX.Game;
using Off = Trainer30XX.Game.GameOffsets;

namespace Trainer30XX.Features;

/// <summary>Mantém a vida sempre no máximo.</summary>
public sealed class InfiniteHealthFeature() : TrainerFeature(
    "hp", "Vida infinita", "Mantém a vida atual igual à vida máxima.")
{
    public override void Apply(GameContext ctx)
    {
        var max = ctx.Memory.Read<int>(ctx.Player + Off.Unit.MaxHp);
        if (ctx.Memory.Read<int>(ctx.Player + Off.Unit.Hp) != max)
            ctx.Memory.Write(ctx.Player + Off.Unit.Hp, max);
    }
}

/// <summary>Trava os nuts da partida num valor.</summary>
public sealed class LockNutsFeature() : ValueFeature(
    "nuts", "Nuts travados", "Mantém os nuts da partida no valor escolhido (compras não descontam).",
    minimum: 0, maximum: 99_999, step: 50, defaultValue: 999)
{
    public override void Apply(GameContext ctx)
    {
        if (ctx.Nuts != (int)Value) ctx.SetNuts((int)Value);
    }
}

/// <summary>Limita a vida de todo boss vivo a uma porcentagem da vida máxima (o golpe seguinte faz o resto).</summary>
public sealed class WeakBossesFeature(ObjectScanner scanner) : ValueFeature(
    "weakboss", "Bosses fracos", "Mantém a vida de todo boss em no máximo esta porcentagem da vida máxima (1% = morre em poucos golpes).",
    minimum: 1, maximum: 99, step: 5, defaultValue: 10)
{
    public override void Apply(GameContext ctx)
    {
        foreach (var boss in scanner.Alive(ctx).Where(o => o.Class != "Pickup"))
        {
            if (!ctx.Memory.TryRead(boss.Address + Off.Unit.MaxHp, out int max) || max <= 0) continue;
            if (!ctx.Memory.TryRead(boss.Address + Off.Unit.Hp, out int hp)) continue;
            var cap = Math.Max(1, (int)(max * Value / 100));
            if (hp > cap) ctx.Memory.Write(boss.Address + Off.Unit.Hp, cap);
        }
    }
}

/// <summary>Mantém as trocas de item ("rerolls") num valor.</summary>
public sealed class LockRerollsFeature() : ValueFeature(
    "rerolls", "Trocas de item travadas", "Mantém as trocas de item no valor escolhido: trocar um aug não gasta nada.",
    minimum: 1, maximum: 999, step: 1, defaultValue: 9)
{
    public override void Apply(GameContext ctx)
    {
        var address = ctx.Static(Off.Static.Rerolls);
        if (ctx.Memory.Read<int>(address) != (int)Value) ctx.Memory.Write(address, (int)Value);
    }
}

/// <summary>
/// Efeito do Triplicate Spirits permanente: todo aug acumulável que entrar vem com N unidades.
/// O jogo guarda "cópias extras do próximo aug"; o recurso mantém esse contador em N − 1.
/// </summary>
public sealed class AugMultiplierFeature() : ValueFeature(
    "augmult", "Multiplicador de augs", "Todo aug acumulável que você pegar vem com esta quantidade (como o Triplicate Spirits, que dá 3).",
    minimum: 2, maximum: 99, step: 1, defaultValue: 3)
{
    public override void Apply(GameContext ctx)
    {
        var address = ctx.Player + Off.Player.ExtraCopies;
        var wanted = (int)Value - 1;
        if (ctx.Memory.Read<int>(address) != wanted) ctx.Memory.Write(address, wanted);
    }

    public override void Restore(GameContext ctx) => ctx.Memory.Write(ctx.Player + Off.Player.ExtraCopies, 0);
}

/// <summary>
/// Oferta fixa: sempre que uma tela "Select an Aug!" abrir (baú, gatinho, prêmio de desafio),
/// troca as opções pelos itens escolhidos. O item recebido muda; a tela pode continuar mostrando o original.
/// </summary>
public sealed partial class OfferOverrideFeature() : TrainerFeature(
    "offer", "Oferta de augs fixa", "Ao abrir uma tela de escolha de aug, troca as opções pelos itens abaixo (vazio = mantém a original).")
{
    private nint _handledFirst;
    private int _handledCount;

    [ObservableProperty] private ItemInfo? _slot1;
    [ObservableProperty] private ItemInfo? _slot2;
    [ObservableProperty] private ItemInfo? _slot3;

    public event Action<string>? Applied;

    public override void Apply(GameContext ctx)
    {
        var (first, count) = ctx.VectorBounds(ctx.Static(Off.Static.AugOffer), 4, 16);
        if (count == 0)
        {
            _handledFirst = 0;
            _handledCount = 0;
            return;
        }
        if (first == _handledFirst && count == _handledCount) return; // já trocada

        var slots = new[] { Slot1, Slot2, Slot3 };
        var changed = new List<string>();
        for (var i = 0; i < Math.Min(count, slots.Length); i++)
        {
            if (slots[i] is not { } item) continue;
            ctx.Memory.Write(first + i * 4, item.Id);
            changed.Add($"{i + 1}: {item.DisplayName}");
        }

        _handledFirst = first;
        _handledCount = count;
        if (changed.Count > 0) Applied?.Invoke("Oferta trocada → " + string.Join(" · ", changed));
    }
}
