using System.Diagnostics;
using System.Text;
using Trainer30XX.Game;
using Off = Trainer30XX.Game.GameOffsets;

namespace Trainer30XX.Infrastructure;

/// <summary>
/// Diagnóstico sem interface (<c>Trainer30XX.exe --selftest relatorio.txt</c>): conecta ao jogo, lê o estado,
/// busca objetos e exercita as escritas reversíveis (nuts, cópias extras), restaurando os valores.
/// </summary>
public static class SelfTest
{
    public static int Run(string reportPath)
    {
        var report = new StringBuilder();
        void Line(string text) => report.AppendLine(text);
        var failures = 0;
        void Check(string name, bool ok, string detail = "")
        {
            Line($"[{(ok ? "OK " : "FALHA")}] {name} {detail}");
            if (!ok) failures++;
        }

        try
        {
            var dir = GameLocator.Find();
            ItemCatalog.Load(dir);
            Check("Catálogo", ItemCatalog.Selectable.Count > 300,
                $"{ItemCatalog.Selectable.Count} itens, {ItemCatalog.Selectable.Count(i => i.IconPath is not null)} com ícone ({dir})");
            Line($"  ex.: {ItemCatalog.Get(737).DisplayName} · {ItemCatalog.Get(491).DisplayName} · ícone {ItemCatalog.Get(491).IconPath}");

            using var session = new GameSession();
            Check("Conexão com o jogo", session.EnsureConnected(), session.LastError ?? $"PID {session.ProcessId}");
            var ctx = session.CreateContext();
            if (ctx is null) return Finish(report, reportPath, failures + 1);

            var scanner = new ObjectScanner();
            var reader = new GameReader(scanner);
            var snap = reader.Read(ctx);
            Line($"Memoria={snap.Memoria:N0} · desafio: {snap.Challenge.TypeName}, meta {snap.Challenge.Goal}, " +
                 $"ativo={snap.Challenge.Active}, bônus={snap.Challenge.Achieved}, tempo={snap.Challenge.Time:0.0}");
            Check("Em partida", snap.InRun);
            if (!snap.InRun) return Finish(report, reportPath, failures);

            Line($"{snap.PlayerName} HP={snap.Hp:0}/{snap.MaxHp:0} Nuts={snap.Nuts} CópiasExtras={snap.ExtraCopies}");
            Line($"Augs: {string.Join(", ", snap.Augs.Select(a => $"{a.Item.DisplayName}×{a.Count}"))}");
            Line($"Cores: {string.Join(", ", snap.Cores.Select(c => c.DisplayName))}");
            Line($"Oferta aberta: {string.Join(", ", snap.Offer.Select(o => o.DisplayName))}");

            var watch = Stopwatch.StartNew();
            var found = scanner.Scan(ctx);
            Check("Busca no heap", true, $"{found.Count} objeto(s) em {watch.ElapsedMilliseconds} ms");
            snap = reader.Read(ctx);
            foreach (var p in snap.Pickups) Line($"  Item no mapa 0x{p.Address:X}: {p.Item.DisplayName}");
            foreach (var b in snap.Bosses) Line($"  Boss {b.Class} \"{b.Name}\": {b.Hp:0}/{b.MaxHp:0}");

            var actions = new TrainerActions(session, scanner);
            var mem = ctx.Memory;

            // Nuts: define e desfaz (só o valor "ganhos" é alterado)
            var gainedAddress = ctx.Static(Off.Static.NutsGained);
            var gainedBefore = mem.Read<int>(gainedAddress);
            var nutsBefore = ctx.Nuts;
            Check("SetNuts(1234)", actions.SetNuts(1234).Success && ctx.Nuts == 1234, $"lido {ctx.Nuts}");
            mem.Write(gainedAddress, gainedBefore);
            Check("  nuts restaurados", ctx.Nuts == nutsBefore, $"{ctx.Nuts}");

            // Cópias extras: define e desfaz
            var extraAddress = ctx.Player + Off.Player.ExtraCopies;
            var extraBefore = mem.Read<int>(extraAddress);
            Check("SetNextAugCopies(5)", actions.SetNextAugCopies(5).Success && mem.Read<int>(extraAddress) == 4);
            mem.Write(extraAddress, extraBefore);
            Check("  cópias restauradas", mem.Read<int>(extraAddress) == extraBefore);
        }
        catch (Exception ex)
        {
            Line($"[FALHA] Exceção: {ex}");
            failures++;
        }

        return Finish(report, reportPath, failures);
    }

    /// <summary>Entrega um item pela função do jogo e lista o que mudou no objeto do jogador (para mapear atributos).</summary>
    public static int RunGive(int itemId, int count, string reportPath)
    {
        var report = new StringBuilder();
        var failures = 0;
        try
        {
            ItemCatalog.Load(GameLocator.Find());
            using var session = new GameSession();
            if (!session.EnsureConnected()) throw new InvalidOperationException(session.LastError);
            var ctx = session.CreateContext()!;
            if (!ctx.InRun) throw new InvalidOperationException("Sem partida.");

            const int size = 0x2400;
            var before = ctx.Memory.ReadBytes(ctx.Player, size);
            using var giver = new ItemGiver(session);
            var result = giver.Give(ItemCatalog.Get(itemId), count);
            report.AppendLine($"[{(result.Success ? "OK " : "FALHA")}] {result.Message}");
            if (!result.Success) failures++;
            Thread.Sleep(300);
            var after = ctx.Memory.ReadBytes(ctx.Player, size);
            for (var o = 0; o < size; o += 4)
            {
                int a = BitConverter.ToInt32(before, o), b = BitConverter.ToInt32(after, o);
                if (a != b) report.AppendLine($"  jogador+0x{o:X}: {a} -> {b}   (float {BitConverter.ToSingle(before, o)} -> {BitConverter.ToSingle(after, o)})");
            }
        }
        catch (Exception ex)
        {
            report.AppendLine($"[FALHA] {ex.Message}");
            failures++;
        }
        return Finish(report, reportPath, failures);
    }

    public static int RunBuild(int count, string reportPath, bool apply)
    {
        var report = new StringBuilder();
        var failures = 0;
        try
        {
            ItemCatalog.Load(GameLocator.Find());
            var plan = BuildPlanner.NinaFullBuild(count);
            report.AppendLine($"Plano: {plan.Count} itens, {plan.Sum(p => p.Count)} unidades no total.");
            foreach (var p in plan) report.AppendLine($"  {p.Item.Id,4} ×{p.Count,-3} {p.Item.DisplayName}");
            if (apply)
            {
                using var session = new GameSession();
                if (!session.EnsureConnected()) throw new InvalidOperationException(session.LastError);
                using var giver = new ItemGiver(session);
                var sw = System.Diagnostics.Stopwatch.StartNew();
                var result = giver.ApplyBuild(plan, new InlineProgress(line => File.AppendAllText(reportPath + ".progress", line + Environment.NewLine)));
                report.AppendLine($"[{(result.Success ? "OK " : "FALHA")}] {result.Message} ({sw.Elapsed.TotalSeconds:0.0} s)");
                if (!result.Success) failures++;
            }
        }
        catch (Exception ex)
        {
            report.AppendLine($"[FALHA] {ex.Message}");
            failures++;
        }
        return Finish(report, reportPath, failures);
    }

    private sealed class InlineProgress(Action<string> report) : IProgress<string>
    {
        public void Report(string value) => report(value);
    }

    private static int Finish(StringBuilder report, string path, int failures)
    {
        report.AppendLine(failures == 0 ? "RESULTADO: tudo OK" : $"RESULTADO: {failures} falha(s)");
        File.WriteAllText(path, report.ToString());
        return failures == 0 ? 0 : 1;
    }
}
