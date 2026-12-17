using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Trainer30XX.Features;
using Trainer30XX.Game;

namespace Trainer30XX.ViewModels;

/// <summary>Painel: estado do jogador, moedas e recursos básicos.</summary>
public sealed partial class DashboardViewModel(TrainerServices services) : ObservableObject
{
    public IReadOnlyList<TrainerFeature> Features { get; } = [services.InfiniteHealth, services.LockNuts, services.LockRerolls];

    /// <summary>Na ordem do menu de pausa do jogo.</summary>
    public IReadOnlyList<StatViewModel> Stats { get; } =
    [
        new(services, CharacterStat.Strength, "statusicon_strength.png"),
        new(services, CharacterStat.Power, "statusicon_power.png"),
        new(services, CharacterStat.Speed, "statusicon_speed.png"),
        new(services, CharacterStat.Jump, "statusicon_jump.png"),
    ];

    [ObservableProperty] private string _rerollsText = "—";
    [ObservableProperty] private double _rerollsInput = 10;

    [RelayCommand]
    private Task SetRerolls() => Task.Run(() => services.Run(services.Actions.SetRerolls((int)RerollsInput)));

    [ObservableProperty] private string _character = "—";
    [ObservableProperty] private string _stateText = "Aguardando o jogo…";
    [ObservableProperty] private double _hp;
    [ObservableProperty] private double _maxHp = 1;
    [ObservableProperty] private string _hpText = "—";
    [ObservableProperty] private string _nutsText = "—";
    [ObservableProperty] private string _memoriaText = "—";
    [ObservableProperty] private string _augCountText = "—";

    [ObservableProperty] private double _nutsInput = 500;
    [ObservableProperty] private double _memoriaInput = 999_999;

    [RelayCommand]
    private Task Heal() => Task.Run(() => services.Run(services.Actions.HealFull()));

    [RelayCommand]
    private Task SetNuts() => Task.Run(() => services.Run(services.Actions.SetNuts((int)NutsInput)));

    [RelayCommand]
    private Task SetMemoria() => Task.Run(() => services.Run(services.Actions.SetMemoria((int)MemoriaInput)));

    public void Update(GameSnapshot? s)
    {
        MemoriaText = s is null ? "—" : s.Memoria.ToString("N0");
        if (s is not { InRun: true })
        {
            StateText = s is null ? "Aguardando o jogo…" : "Fora de partida";
            Character = "—";
            HpText = NutsText = AugCountText = RerollsText = "—";
            foreach (var stat in Stats) stat.Update(null);
            Hp = 0;
            return;
        }

        Character = s.PlayerName.Length > 0 ? s.PlayerName : "Jogador";
        StateText = s.Hp <= 0 ? "Sem vida" : "Em partida";
        Hp = s.Hp;
        MaxHp = Math.Max(s.MaxHp, 1);
        HpText = $"{s.Hp:0} / {s.MaxHp:0}";
        NutsText = s.Nuts.ToString("N0");
        RerollsText = s.Stats.Rerolls.ToString("N0");
        Stats[0].Update(s.Stats.Strength);
        Stats[1].Update(s.Stats.Power);
        Stats[2].Update(s.Stats.Speed);
        Stats[3].Update(s.Stats.Jump);
        var units = s.Augs.Sum(a => a.Count);
        AugCountText = $"{units} aug(s) · {s.Cores.Count} core(s)";
    }
}
