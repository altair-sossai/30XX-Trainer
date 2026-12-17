using System.Collections.ObjectModel;
using System.Windows.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using Trainer30XX.Game;
using Trainer30XX.Infrastructure;
using Trainer30XX.Memory;

namespace Trainer30XX.ViewModels;

/// <summary>ViewModel da janela principal: conexão com o jogo e atualização periódica do estado.</summary>
public sealed partial class MainViewModel : ObservableObject, IDisposable
{
    private static readonly TimeSpan AutoScanInterval = TimeSpan.FromSeconds(5);

    private readonly TrainerServices _services;
    private readonly DispatcherTimer _refreshTimer;
    private int _refreshing;
    private bool _wasInRun;

    public MainViewModel(TrainerServices services)
    {
        _services = services;
        ItemCatalog.Load(GameLocator.Find());
        services.Log.Info(ItemCatalog.GameDirectory is { } dir
            ? $"Catálogo: {ItemCatalog.Selectable.Count} itens lidos de {dir}."
            : "Pasta do jogo não encontrada: o catálogo mostra só os nomes internos.");

        Dashboard = new DashboardViewModel(services);
        Inventory = new InventoryViewModel(services);
        Items = new ItemsViewModel(services);
        World = new WorldViewModel(services);

        _refreshTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(400) };
        _refreshTimer.Tick += async (_, _) => await RefreshAsync();
        _refreshTimer.Start();
        _services.Engine.Start();
        _services.Log.Info("Trainer iniciado. Aguardando o jogo…");
    }

    public DashboardViewModel Dashboard { get; }
    public InventoryViewModel Inventory { get; }
    public ItemsViewModel Items { get; }
    public WorldViewModel World { get; }
    public ObservableCollection<string> LogEntries => _services.Log.Entries;

    [ObservableProperty] private bool _isConnected;
    [ObservableProperty] private string _connectionText = "Desconectado";

    private async Task RefreshAsync()
    {
        if (Interlocked.Exchange(ref _refreshing, 1) == 1) return; // evita leituras sobrepostas
        try
        {
            var connected = _services.Session.IsConnected;
            if (connected != IsConnected)
            {
                IsConnected = connected;
                _services.Log.Info(connected ? $"Conectado ao jogo (PID {_services.Session.ProcessId})." : "Jogo desconectado.");
                if (connected && ItemCatalog.GameDirectory is null) ItemCatalog.Load(_services.Session.GameDirectory);
            }

            if (!connected)
            {
                ConnectionText = _services.Session.LastError ?? "Desconectado";
                Publish(null);
                return;
            }

            GameSnapshot? snapshot;
            try
            {
                snapshot = await Task.Run(() =>
                {
                    var ctx = _services.Session.CreateContext();
                    if (ctx is null) return null;
                    AutoScan(ctx);
                    return _services.Reader.Read(ctx);
                });
            }
            catch (MemoryAccessException ex)
            {
                _services.Log.Error($"Leitura falhou: {ex.Message}");
                snapshot = null;
            }

            ConnectionText = snapshot is { InRun: true }
                ? $"Conectado · PID {_services.Session.ProcessId} · em partida"
                : $"Conectado · PID {_services.Session.ProcessId} · fora de partida";
            Publish(snapshot);
        }
        finally
        {
            Interlocked.Exchange(ref _refreshing, 0);
        }
    }

    /// <summary>Busca itens/bosses no heap ao entrar numa partida e, se ligado, a cada poucos segundos.</summary>
    private void AutoScan(GameContext ctx)
    {
        var inRun = ctx.InRun;
        var due = Items.AutoScan && DateTime.Now - _services.Scanner.LastScan >= AutoScanInterval;
        if (inRun && (!_wasInRun || due)) _services.Scanner.Scan(ctx);
        if (!inRun) _services.Scanner.Clear();
        _wasInRun = inRun;
    }

    private void Publish(GameSnapshot? snapshot)
    {
        Dashboard.Update(snapshot);
        Inventory.Update(snapshot);
        Items.Update(snapshot);
        World.Update(snapshot);
    }

    public void Dispose()
    {
        _refreshTimer.Stop();
        _services.Dispose();
    }
}
