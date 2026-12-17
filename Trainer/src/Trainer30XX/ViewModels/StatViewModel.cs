using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Trainer30XX.Game;

namespace Trainer30XX.ViewModels;

/// <summary>Um atributo do menu de pausa (força, poder, velocidade ou pulo): valor atual e edição.</summary>
public sealed partial class StatViewModel(TrainerServices services, CharacterStat stat, string iconFile) : ObservableObject
{
    public CharacterStat Stat { get; } = stat;
    public string Name { get; } = TrainerActions.StatName(stat);

    /// <summary>Ícone do próprio jogo (lido da pasta de instalação; não vai no repositório).</summary>
    public string? IconPath => ItemCatalog.GameDirectory is { } dir
        ? Path.Combine(dir, "img", "UI", "menu_d", iconFile)
        : null;

    [ObservableProperty] private string _currentText = "—";
    [ObservableProperty] private double _input = 5;

    [RelayCommand]
    private Task Apply() => Task.Run(() => services.Run(services.Actions.SetStat(Stat, (long)Input)));

    public void Update(long? value)
    {
        CurrentText = value is { } v ? v.ToString("+0;-0;+0") : "—";
        OnPropertyChanged(nameof(IconPath));
    }
}
