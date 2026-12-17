using Trainer30XX.Memory;
using Off = Trainer30XX.Game.GameOffsets;

namespace Trainer30XX.Game;

public readonly record struct ActionResult(bool Success, string Message)
{
    public static ActionResult Ok(string message) => new(true, message);
    public static ActionResult Fail(string message) => new(false, message);
}

/// <summary>Ações pontuais (executadas uma vez) sobre o jogo em execução.</summary>
public sealed class TrainerActions(GameSession session, ObjectScanner scanner)
{
    public ActionResult HealFull() => WithRun(ctx =>
    {
        var max = ctx.Memory.Read<int>(ctx.Player + Off.Unit.MaxHp);
        ctx.Memory.Write(ctx.Player + Off.Unit.Hp, max);
        return ActionResult.Ok("Vida restaurada.");
    });

    public ActionResult SetNuts(int value) => WithRun(ctx =>
    {
        ctx.SetNuts(value);
        return ActionResult.Ok($"Nuts = {value}.");
    });

    public ActionResult SetMemoria(int value) => WithContext(ctx =>
    {
        value = Math.Clamp(value, 0, Off.Static.MemoriaCap);
        ctx.Memory.Write(ctx.Static(Off.Static.Memoria), value);
        return ActionResult.Ok($"Memoria = {value:N0}.");
    });

    public static int StatOffset(CharacterStat stat) => stat switch
    {
        CharacterStat.Strength => Off.Player.Strength,
        CharacterStat.Power => Off.Player.Power,
        CharacterStat.Speed => Off.Player.Speed,
        _ => Off.Player.Jump,
    };

    public static string StatName(CharacterStat stat) => stat switch
    {
        CharacterStat.Strength => "Força",
        CharacterStat.Power => "Poder",
        CharacterStat.Speed => "Velocidade",
        _ => "Pulo",
    };

    /// <summary>Define o bônus de um atributo (o número "+N" do menu de pausa).</summary>
    public ActionResult SetStat(CharacterStat stat, long value) => WithRun(ctx =>
    {
        value = Math.Clamp(value, -99, 999);
        ctx.Memory.Write(ctx.Player + StatOffset(stat), value);
        return ActionResult.Ok($"{StatName(stat)} = {value:+0;-0;0}.");
    });

    public ActionResult SetRerolls(int value) => WithRun(ctx =>
    {
        value = Math.Clamp(value, 0, 9999);
        ctx.Memory.Write(ctx.Static(Off.Static.Rerolls), value);
        return ActionResult.Ok($"Trocas de item = {value}.");
    });

    /// <summary>O próximo aug acumulável que entrar vem com <paramref name="total"/> unidades.</summary>
    public ActionResult SetNextAugCopies(int total) => WithRun(ctx =>
    {
        ctx.Memory.Write(ctx.Player + Off.Player.ExtraCopies, Math.Max(0, total - 1));
        return ActionResult.Ok($"O próximo aug acumulável virá ×{total}.");
    });

    /// <summary>Troca uma opção da tela "Select an Aug!" aberta (muda o item recebido; a tela não redesenha).</summary>
    public ActionResult SetOfferSlot(int slot, ItemInfo item) => WithRun(ctx =>
    {
        var (first, count) = ctx.VectorBounds(ctx.Static(Off.Static.AugOffer), 4, 16);
        if (count == 0) return ActionResult.Fail("Nenhuma tela de escolha de aug aberta.");
        if (slot < 0 || slot >= count) return ActionResult.Fail($"A oferta só tem {count} opção(ões).");
        ctx.Memory.Write(first + slot * 4, item.Id);
        return ActionResult.Ok($"Opção {slot + 1} → {item.DisplayName}.");
    });

    /// <summary>Transforma um item solto no mapa em outro (nome, ícone e efeito mudam na hora).</summary>
    public ActionResult TransformPickup(nint address, ItemInfo item) => WithRun(ctx =>
    {
        if (!ctx.Memory.TryRead(address, out nint vt) || vt != ctx.ModuleBase + Off.VTable.Pickup)
            return ActionResult.Fail("Esse item não existe mais (já foi pego?).");
        ctx.Memory.Write(address + Off.Pickup.ItemId, item.Id);
        return ActionResult.Ok($"Item no mapa → {item.DisplayName}.");
    });

    /// <summary>Define a vida de um boss (em pontos de vida, como o jogo mostra). Confere a vtable antes.</summary>
    public ActionResult SetBossHp(nint address, double hp) => WithRun(ctx =>
    {
        if (!IsBoss(ctx, address)) return ActionResult.Fail("Esse boss não existe mais.");
        var max = ctx.Memory.Read<int>(address + Off.Unit.MaxHp);
        var value = (int)Math.Clamp(hp * Off.Unit.HpScale, 1, max); // 1 = um golpe derruba
        ctx.Memory.Write(address + Off.Unit.Hp, value);
        return ActionResult.Ok($"Vida do boss = {value / (double)Off.Unit.HpScale:0} / {max / (double)Off.Unit.HpScale:0}.");
    });

    private static bool IsBoss(GameContext ctx, nint address) =>
        ctx.Memory.TryRead(address, out nint vt) && Off.VTable.Bosses.ContainsKey((int)(vt - ctx.ModuleBase));

    public ActionResult ScanObjects() => WithRun(ctx =>
    {
        var found = scanner.Scan(ctx);
        var pickups = found.Count(f => f.Class == "Pickup");
        return ActionResult.Ok($"Busca concluída: {pickups} item(ns) e {found.Count - pickups} boss(es) na memória.");
    });

    private ActionResult WithRun(Func<GameContext, ActionResult> action) => WithContext(ctx =>
        ctx.InRun ? action(ctx) : ActionResult.Fail("Nenhuma partida em andamento."));

    private ActionResult WithContext(Func<GameContext, ActionResult> action)
    {
        var ctx = session.CreateContext();
        if (ctx is null) return ActionResult.Fail("Jogo não conectado.");
        try
        {
            return action(ctx);
        }
        catch (MemoryAccessException ex)
        {
            return ActionResult.Fail($"Erro de memória: {ex.Message}");
        }
    }
}
