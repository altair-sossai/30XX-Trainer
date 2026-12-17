using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Trainer30XX.Features;
using Trainer30XX.Game;

namespace Trainer30XX.ViewModels;

/// <summary>Um boss vivo: vida ao vivo e ações (definir vida, deixar com 1, encher).</summary>
public sealed partial class BossViewModel(TrainerServices services, nint address) : ObservableObject
{
    public nint Address { get; } = address;

    [ObservableProperty] private string _name = "";
    [ObservableProperty] private string _class = "";
    [ObservableProperty] private double _hp;
    [ObservableProperty] private double _maxHp = 1;
    [ObservableProperty] private string _hpText = "";
    [ObservableProperty] private double _hpInput = 1;

    [RelayCommand]
    private Task SetHp() => Task.Run(() => services.Run(services.Actions.SetBossHp(Address, HpInput)));

    /// <summary>Deixa com 1 de vida: o próximo golpe derruba (o jogo cuida da morte normalmente).</summary>
    [RelayCommand]
    private Task OneHp() => Task.Run(() => services.Run(services.Actions.SetBossHp(Address, 1)));

    [RelayCommand]
    private Task FullHp() => Task.Run(() => services.Run(services.Actions.SetBossHp(Address, MaxHp)));

    public void Update(BossInfo b)
    {
        Name = b.Name.Length > 0 ? b.Name : b.Class;
        Class = b.Class;
        Hp = b.Hp;
        MaxHp = Math.Max(b.MaxHp, 1);
        HpText = $"{b.Hp:0} / {b.MaxHp:0}";
    }
}

/// <summary>Desafio "BONUS" e bosses (vida editável).</summary>
public sealed partial class WorldViewModel(TrainerServices services) : ObservableObject
{
    public ObservableCollection<BossViewModel> Bosses { get; } = [];
    public WeakBossesFeature WeakBosses => services.WeakBosses;

    [ObservableProperty] private string _challengeState = "—";
    [ObservableProperty] private string _challengeType = "—";
    [ObservableProperty] private string _challengeGoal = "—";
    [ObservableProperty] private string _challengeTime = "—";

    public void Update(GameSnapshot? s)
    {
        if (s is null)
        {
            ChallengeState = ChallengeType = ChallengeGoal = ChallengeTime = "—";
            Bosses.Clear();
            return;
        }

        var c = s.Challenge;
        ChallengeState = c.Active ? "Desafio em andamento" : c.Achieved ? "Último desafio: bônus conquistado" : "Nenhum desafio ativo";
        ChallengeType = c.TypeName;
        ChallengeGoal = c.Goal.ToString("0.##");
        ChallengeTime = c.Time > 0 ? TimeSpan.FromSeconds(c.Time).ToString(@"m\:ss\.f") : "—";

        // Mantém os mesmos objetos (o campo de vida digitado não some a cada atualização).
        var alive = s.Bosses.ToDictionary(b => b.Address);
        for (var i = Bosses.Count - 1; i >= 0; i--)
            if (!alive.ContainsKey(Bosses[i].Address)) Bosses.RemoveAt(i);
        foreach (var b in s.Bosses)
        {
            var vm = Bosses.FirstOrDefault(x => x.Address == b.Address);
            if (vm is null) Bosses.Add(vm = new BossViewModel(services, b.Address));
            vm.Update(b);
        }
    }
}
