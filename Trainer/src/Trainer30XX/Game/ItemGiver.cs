using Trainer30XX.Injection;
using Trainer30XX.Memory;
using Off = Trainer30XX.Game.GameOffsets;

namespace Trainer30XX.Game;

/// <summary>
/// Dá augs e cores chamando a função do próprio jogo que entrega um item ao jogador
/// (a mesma usada ao pegar um item do chão), via <see cref="GameHook"/>. Assim o efeito do item é aplicado.
/// </summary>
public sealed record BuildEntry(ItemInfo Item, int Count);

public sealed class ItemGiver(GameSession session) : IDisposable
{
    /// <summary><c>AplicarItem(sPlayer*, int id, int flag)</c>: aplica o efeito do item — 30XX 1.4.1.</summary>
    public const int ApplyItemRva = 0x4B1610;

    /// <summary>
    /// <c>GuardarItem(sPlayer*, int id, int tipo, bool, int espaço, int*, bool, bool, bool, int, vector*, bloco*)</c>:
    /// coloca o item na lista de augs/cores. Argumentos copiados da chamada que o jogo faz para cada cópia extra.
    /// </summary>
    public const int StoreItemRva = 0x4CA010;

    private GameHook? _hook;
    private int _hookedProcessId;

    public bool HookInstalled => _hook is { IsInstalled: true };

    public ActionResult Give(ItemInfo item, int count = 1) => Execute(ctx =>
    {
        count = Math.Clamp(count, 1, 999);
        var before = InventoryCount(ctx);
        GiveCore(ctx, item.Id, count);
        var after = InventoryCount(ctx);

        return after > before
            ? ActionResult.Ok($"{item.DisplayName} ×{count} adicionado ({after - before} entrada(s) no inventário).")
            : ActionResult.Ok($"{item.DisplayName} entregue ×{count}. O inventário não mudou: o item pode ter efeito imediato, ser arma/power ou não ser acumulável.");
    });

    /// <summary>
    /// Deixa a pilha de um aug com exatamente <paramref name="target"/> unidades: entrega pela rotina do jogo
    /// se faltar, tira cópias das duas listas de augs se sobrar (usado para a sucata/Scrapbits).
    /// </summary>
    public ActionResult SetAugCount(ItemInfo item, int target) => Execute(ctx =>
    {
        target = Math.Clamp(target, 0, 999);
        var current = ctx.ReadIntVector(ctx.Player + Off.Player.Augs, maxItems: 100_000).Count(id => id == item.Id);
        if (target > current) GiveCore(ctx, item.Id, target - current);
        else if (target < current) RemoveAugCopies(ctx, item.Id, current - target);
        var now = ctx.ReadIntVector(ctx.Player + Off.Player.Augs, maxItems: 100_000).Count(id => id == item.Id);
        return ActionResult.Ok($"{item.DisplayName}: {current} → {now}.");
    });

    /// <summary>Aplica uma build: para cada item, completa até a quantidade pedida. Reporta o progresso.</summary>
    public ActionResult ApplyBuild(IReadOnlyList<BuildEntry> entries, IProgress<string>? progress = null) => Execute(ctx =>
    {
        var augs = ctx.ReadIntVector(ctx.Player + Off.Player.Augs, maxItems: 100_000).GroupBy(i => i).ToDictionary(g => g.Key, g => g.Count());
        var cores = ctx.ReadIntVector(ctx.Player + Off.Player.Cores, Off.Player.CoreStride, 100_000).GroupBy(i => i).ToDictionary(g => g.Key, g => g.Count());
        // Velocidade e pulo voltam ao valor de antes no fim: itens como Contractor Plus/Omega ×50
        // deixavam a Nina rápida demais para controlar (+1665 de velocidade).
        var speed = ctx.Memory.Read<long>(ctx.Player + Off.Player.Speed);
        var jump = ctx.Memory.Read<long>(ctx.Player + Off.Player.Jump);
        int given = 0, units = 0;
        for (var i = 0; i < entries.Count; i++)
        {
            var (item, target) = (entries[i].Item, entries[i].Count);
            var have = (augs.GetValueOrDefault(item.Id)) + (cores.GetValueOrDefault(item.Id));
            var missing = target - have;
            if (missing <= 0) continue;
            progress?.Report($"Build: {i + 1}/{entries.Count} · {item.DisplayName} ×{missing}");
            GiveCore(ctx, item.Id, missing);
            given++;
            units += missing;
        }
        ctx.Memory.Write(ctx.Player + Off.Player.Speed, speed);
        ctx.Memory.Write(ctx.Player + Off.Player.Jump, jump);
        return ActionResult.Ok($"Build aplicada: {given} item(ns) completados, {units} unidade(s) entregues. Velocidade e pulo mantidos.");
    });

    private void GiveCore(GameContext ctx, int id, int count)
    {
        var hook = _hook!;
        // Efeito primeiro (como o jogo faz ao pegar), depois guarda na lista. Lotes de até 50 por quadro.
        for (var done = 0; done < count; done += 50)
        {
            var n = Math.Min(50, count - done);
            hook.CallRepeated(ctx.Static(ApplyItemRva), n, ctx.Player, id, 0);
            hook.CallRepeated(ctx.Static(StoreItemRva), n,
                ctx.Player, id, PickupType(id), 0,
                -1,                     // espaço: automático
                hook.Scratch,           // int de saída
                0, 0, 0,
                -1,
                hook.Scratch + 0x20,    // vetor vazio
                hook.Scratch + 0x40);   // bloco de 64 bytes zerado
        }
    }

    /// <summary>Remove <paramref name="count"/> cópias de um aug das duas listas espelhadas, com o jogo pausado.</summary>
    private static void RemoveAugCopies(GameContext ctx, int id, int count)
    {
        ctx.Memory.SuspendProcess();
        try
        {
            foreach (var offset in new[] { Off.Player.Augs, Off.Player.AugsMirror })
            {
                var vector = ctx.Player + offset;
                var (first, n) = ctx.VectorBounds(vector, 4, 100_000);
                var ids = ctx.ReadIntVector(vector, maxItems: 100_000).ToList();
                var toRemove = count;
                for (var i = ids.Count - 1; i >= 0 && toRemove > 0; i--)
                    if (ids[i] == id) { ids.RemoveAt(i); toRemove--; }
                var bytes = new byte[ids.Count * 4];
                Buffer.BlockCopy(ids.ToArray(), 0, bytes, 0, bytes.Length);
                if (bytes.Length > 0) ctx.Memory.WriteBytes(first, bytes);
                ctx.Memory.Write(vector + Off.Vector.Last, first + bytes.Length);
            }
        }
        finally
        {
            ctx.Memory.ResumeProcess();
        }
    }

    private static int InventoryCount(GameContext ctx) =>
        ctx.ReadIntVector(ctx.Player + Off.Player.Augs, maxItems: 100_000).Count +
        ctx.ReadIntVector(ctx.Player + Off.Player.Cores, Off.Player.CoreStride, 100_000).Count;

    /// <summary>Tipo do pickup para um ID, como o jogo calcula ao criar um item no chão (30XX.exe+0x417C96).</summary>
    public static int PickupType(int id) => id switch
    {
        >= 1 and <= 8 or >= 0x80 and <= 0x84 or >= 0x353 and <= 0x359 or 0x86 or 0x3D9 => 0,
        >= 0x0E and <= 0x36 or >= 0x6D and <= 0x7A or >= 0x24F and <= 0x261 or >= 0x361 and <= 0x382 => 8,
        >= 0x2F8 and <= 0x33A => 9,
        >= 0x2EE and <= 0x2F7 => 10,
        >= 0x96 and <= 0xCF or >= 0x263 and <= 0x275 => 2,
        _ => 1,
    };

    private ActionResult Execute(Func<GameContext, ActionResult> action)
    {
        var ctx = session.CreateContext();
        if (ctx is null) return ActionResult.Fail("Jogo não conectado.");
        if (!ctx.InRun) return ActionResult.Fail("Nenhuma partida em andamento.");
        try
        {
            EnsureHook(ctx);
            return action(ctx);
        }
        catch (Exception ex) when (ex is MemoryAccessException or InvalidOperationException or TimeoutException)
        {
            return ActionResult.Fail(ex.Message);
        }
    }

    private void EnsureHook(GameContext ctx)
    {
        if (_hook is { IsInstalled: true } && _hookedProcessId == session.ProcessId) return;
        _hook = new GameHook(ctx.Memory); // processo novo: o gancho antigo morreu junto com ele
        _hook.Install(ctx.ModuleBase);
        _hookedProcessId = session.ProcessId;
    }

    public void Dispose() => _hook?.Uninstall();
}
