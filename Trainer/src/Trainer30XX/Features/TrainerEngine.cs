using Trainer30XX.Game;
using Trainer30XX.Memory;

namespace Trainer30XX.Features;

/// <summary>
/// Laço em segundo plano: mantém a conexão com o jogo e aplica os recursos ligados.
/// </summary>
public sealed class TrainerEngine : IDisposable
{
    private static readonly TimeSpan TickInterval = TimeSpan.FromMilliseconds(50);
    private static readonly TimeSpan ReconnectInterval = TimeSpan.FromSeconds(1);

    private readonly GameSession _session;
    private readonly IReadOnlyList<TrainerFeature> _features;
    private CancellationTokenSource? _cts;
    private Task? _loop;
    private DateTime _lastConnectAttempt = DateTime.MinValue;

    public TrainerEngine(GameSession session, IReadOnlyList<TrainerFeature> features)
    {
        _session = session;
        _features = features;
    }

    /// <summary>Último erro de execução de um recurso (para exibir no log).</summary>
    public event Action<string>? FeatureError;

    public void Start()
    {
        if (_loop is not null) return;
        _cts = new CancellationTokenSource();
        _loop = Task.Run(() => RunAsync(_cts.Token));
    }

    public void Stop()
    {
        _cts?.Cancel();
        try { _loop?.Wait(TimeSpan.FromSeconds(1)); } catch (AggregateException) { }
        _loop = null;
    }

    private async Task RunAsync(CancellationToken token)
    {
        using var timer = new PeriodicTimer(TickInterval);
        try
        {
            while (await timer.WaitForNextTickAsync(token))
            {
                var now = DateTime.UtcNow;
                if (now - _lastConnectAttempt >= ReconnectInterval)
                {
                    _lastConnectAttempt = now;
                    if (!_session.EnsureConnected())
                    {
                        ResetActive();
                        continue;
                    }
                }

                if (_session.IsConnected) Tick();
            }
        }
        catch (OperationCanceledException)
        {
            // encerramento normal
        }
    }

    private void Tick()
    {
        var ctx = _session.CreateContext();
        if (ctx is null) return;

        var inGameplay = SafeInGameplay(ctx);
        foreach (var feature in _features)
        {
            try
            {
                if (feature.IsEnabled && inGameplay)
                {
                    if (!feature.Active)
                    {
                        feature.Activate(ctx);
                        feature.Active = true;
                    }
                    feature.Apply(ctx);
                }
                else if (feature.Active && (!feature.IsEnabled))
                {
                    feature.Active = false;
                    if (inGameplay) feature.Restore(ctx);
                }
                else if (feature.Active && !inGameplay)
                {
                    // Saiu da partida: as instâncias originais deixaram de existir; reativa na próxima.
                    feature.Active = false;
                }
            }
            catch (MemoryAccessException ex)
            {
                FeatureError?.Invoke($"{feature.Title}: {ex.Message}");
            }
        }
    }

    private static bool SafeInGameplay(GameContext ctx)
    {
        try { return ctx.InRun; }
        catch (MemoryAccessException) { return false; }
    }

    private void ResetActive()
    {
        foreach (var f in _features) f.Active = false;
    }

    public void Dispose() => Stop();
}
