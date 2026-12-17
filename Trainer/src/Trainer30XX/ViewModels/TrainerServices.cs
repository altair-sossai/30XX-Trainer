using Trainer30XX.Features;
using Trainer30XX.Game;
using Trainer30XX.Infrastructure;

namespace Trainer30XX.ViewModels;

/// <summary>Raiz de composição: cria e agrupa os serviços e recursos do trainer.</summary>
public sealed class TrainerServices : IDisposable
{
    public TrainerServices()
    {
        Session = new GameSession();
        Scanner = new ObjectScanner();
        Reader = new GameReader(Scanner);
        Actions = new TrainerActions(Session, Scanner);
        Log = new LogService();

        InfiniteHealth = new InfiniteHealthFeature();
        LockNuts = new LockNutsFeature();
        LockRerolls = new LockRerollsFeature();
        WeakBosses = new WeakBossesFeature(Scanner);
        Giver = new ItemGiver(Session);
        AugMultiplier = new AugMultiplierFeature();
        OfferOverride = new OfferOverrideFeature();
        OfferOverride.Applied += Log.Info;

        AllFeatures = [InfiniteHealth, LockNuts, LockRerolls, WeakBosses, AugMultiplier, OfferOverride];
        Engine = new TrainerEngine(Session, AllFeatures);
        Engine.FeatureError += Log.Error;
    }

    public GameSession Session { get; }
    public ObjectScanner Scanner { get; }
    public GameReader Reader { get; }
    public TrainerActions Actions { get; }
    public LogService Log { get; }
    public TrainerEngine Engine { get; }

    public InfiniteHealthFeature InfiniteHealth { get; }
    public LockNutsFeature LockNuts { get; }
    public LockRerollsFeature LockRerolls { get; }
    public WeakBossesFeature WeakBosses { get; }
    /// <summary>Entrega itens pela função do próprio jogo (instala um desvio no jogo na primeira vez).</summary>
    public ItemGiver Giver { get; }
    public AugMultiplierFeature AugMultiplier { get; }
    public OfferOverrideFeature OfferOverride { get; }
    public IReadOnlyList<TrainerFeature> AllFeatures { get; }

    public void Run(ActionResult result)
    {
        if (result.Success) Log.Info(result.Message);
        else Log.Error(result.Message);
    }

    public void Dispose()
    {
        // Desliga os recursos antes de sair para devolver os valores originais ao jogo.
        foreach (var f in AllFeatures) f.IsEnabled = false;
        Thread.Sleep(150);
        Engine.Dispose();
        Giver.Dispose(); // remove o desvio do código do jogo
        Session.Dispose();
    }
}
