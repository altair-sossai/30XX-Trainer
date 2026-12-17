using System.Text;
using Off = Trainer30XX.Game.GameOffsets;

namespace Trainer30XX.Game;

/// <summary>Lê o estado do jogo e produz snapshots imutáveis para a interface (somente leitura).</summary>
public sealed class GameReader(ObjectScanner scanner)
{
    public GameSnapshot Read(GameContext ctx)
    {
        var mem = ctx.Memory;
        mem.TryRead(ctx.Static(Off.Static.Memoria), out int memoria);
        var challenge = ReadChallenge(ctx);
        var p = ctx.Player;

        if (p == 0)
            return new GameSnapshot(false, "", 0, 0, 0, memoria, 0, [], [], [], [], [], challenge, CharacterStats.Empty);

        mem.TryRead(p + Off.Unit.Hp, out int hp);
        mem.TryRead(p + Off.Unit.MaxHp, out int maxHp);
        mem.TryRead(p + Off.Player.ExtraCopies, out int extra);

        var augs = ctx.ReadIntVector(p + Off.Player.Augs, maxItems: 100_000)
            .GroupBy(id => id)
            .Select(g => new ItemStack(ItemCatalog.Get(g.Key), g.Count()))
            .ToList();
        var cores = ctx.ReadIntVector(p + Off.Player.Cores, Off.Player.CoreStride, 100_000).Select(ItemCatalog.Get).ToList();
        var offer = ctx.ReadIntVector(ctx.Static(Off.Static.AugOffer), maxItems: 16).Select(ItemCatalog.Get).ToList();

        mem.TryRead(p + Off.Player.Strength, out long strength);
        mem.TryRead(p + Off.Player.Power, out long power);
        mem.TryRead(p + Off.Player.Speed, out long speed);
        mem.TryRead(p + Off.Player.Jump, out long jump);
        mem.TryRead(ctx.Static(Off.Static.Rerolls), out int rerolls);
        var stats = new CharacterStats(strength, power, speed, jump, rerolls);

        var alive = scanner.Alive(ctx);
        return new GameSnapshot(
            true, ReadName(ctx, p), hp / (double)Off.Unit.HpScale, maxHp / (double)Off.Unit.HpScale,
            ctx.Nuts, memoria, extra, augs, cores, offer,
            ReadPickups(ctx, alive), ReadBosses(ctx, alive), challenge, stats);
    }

    private static List<MapPickup> ReadPickups(GameContext ctx, IReadOnlyList<FoundObject> objects)
    {
        var result = new List<MapPickup>();
        foreach (var o in objects.Where(o => o.Class == "Pickup"))
        {
            if (!ctx.Memory.TryRead(o.Address + Off.Pickup.Kind, out int kind) || kind != Off.Pickup.AugKind) continue;
            if (!ctx.Memory.TryRead(o.Address + Off.Pickup.ItemId, out int id) || id is <= 0 or > 4096) continue;
            result.Add(new MapPickup(o.Address, ItemCatalog.Get(id)));
        }
        return result;
    }

    private static List<BossInfo> ReadBosses(GameContext ctx, IReadOnlyList<FoundObject> objects)
    {
        var result = new List<BossInfo>();
        foreach (var o in objects.Where(o => o.Class != "Pickup"))
        {
            if (!ctx.Memory.TryRead(o.Address + Off.Unit.MaxHp, out int max) || max <= 0) continue;
            ctx.Memory.TryRead(o.Address + Off.Unit.Hp, out int hp);
            result.Add(new BossInfo(o.Address, o.Class, ReadName(ctx, o.Address),
                Math.Max(0, hp) / (double)Off.Unit.HpScale, max / (double)Off.Unit.HpScale));
        }
        return result;
    }

    private static ChallengeInfo ReadChallenge(GameContext ctx)
    {
        var mem = ctx.Memory;
        mem.TryRead(ctx.Static(Off.Static.ChallengeType), out double type);
        mem.TryRead(ctx.Static(Off.Static.ChallengeGoal), out double goal);
        mem.TryRead(ctx.Static(Off.Static.ChallengeActive), out byte active);
        mem.TryRead(ctx.Static(Off.Static.ChallengeAchieved), out byte achieved);
        mem.TryRead(ctx.Static(Off.Static.ChallengeTime), out double time);
        return new ChallengeInfo((int)type, goal, active != 0, achieved != 0, time);
    }

    private static string ReadName(GameContext ctx, nint unit)
    {
        var raw = new byte[16];
        if (!ctx.Memory.TryReadInto(unit + Off.Unit.Name, raw)) return "";
        var end = Array.IndexOf(raw, (byte)0);
        return Encoding.ASCII.GetString(raw, 0, end < 0 ? raw.Length : end);
    }
}
