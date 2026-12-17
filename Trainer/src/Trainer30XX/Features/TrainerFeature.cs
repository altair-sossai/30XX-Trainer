using CommunityToolkit.Mvvm.ComponentModel;
using Trainer30XX.Game;

namespace Trainer30XX.Features;

/// <summary>
/// Recurso contínuo: enquanto ligado, <see cref="Apply"/> é chamado a cada ciclo do motor.
/// Ao desligar, <see cref="Restore"/> devolve o valor original quando aplicável.
/// </summary>
public abstract partial class TrainerFeature(string id, string title, string description) : ObservableObject
{
    public string Id { get; } = id;
    public string Title { get; } = title;
    public string Description { get; } = description;

    [ObservableProperty] private bool _isEnabled;

    /// <summary>Controlado pelo motor: indica se o recurso já foi ativado em memória.</summary>
    internal bool Active { get; set; }

    /// <summary>Chamado uma vez ao ativar (para capturar valores originais).</summary>
    public virtual void Activate(GameContext ctx) { }

    public abstract void Apply(GameContext ctx);

    public virtual void Restore(GameContext ctx) { }
}

/// <summary>Recurso com um valor numérico ajustável (multiplicador, quantidade...).</summary>
public abstract partial class ValueFeature(
    string id, string title, string description,
    double minimum, double maximum, double step, double defaultValue)
    : TrainerFeature(id, title, description)
{
    public double Minimum { get; } = minimum;
    public double Maximum { get; } = maximum;
    public double Step { get; } = step;
    public double DefaultValue { get; } = defaultValue;

    [ObservableProperty] private double _value = defaultValue;
}
