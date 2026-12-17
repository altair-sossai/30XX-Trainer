using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Trainer30XX.Features;
using Trainer30XX.Game;

namespace Trainer30XX.ViewModels;

/// <summary>Uma opção da tela "Select an Aug!" aberta agora.</summary>
public sealed partial class OfferSlotViewModel(int index, TrainerServices services) : ObservableObject
{
    public int Index { get; } = index;
    public string Label => $"Opção {Index + 1}";

    [ObservableProperty] private ItemInfo? _current;
    [ObservableProperty] private ItemInfo? _replacement;

    [RelayCommand]
    private Task Apply() => Replacement is { } item
        ? Task.Run(() => services.Run(services.Actions.SetOfferSlot(Index, item)))
        : Task.CompletedTask;
}

/// <summary>Um item solto no mapa, que pode ser transformado em outro.</summary>
public sealed partial class PickupViewModel(nint address, TrainerServices services) : ObservableObject
{
    public nint Address { get; } = address;

    [ObservableProperty] private ItemInfo? _current;
    [ObservableProperty] private ItemInfo? _replacement;

    [RelayCommand]
    private Task Transform() => Replacement is { } item
        ? Task.Run(() => services.Run(services.Actions.TransformPickup(Address, item)))
        : Task.CompletedTask;
}

/// <summary>Escolhas de aug (oferta aberta e oferta fixa) e itens soltos no mapa.</summary>
public sealed partial class ItemsViewModel(TrainerServices services) : ObservableObject
{
    private int _catalogVersion = ItemCatalog.Version;

    public IReadOnlyList<ItemInfo> Catalog => ItemCatalog.Selectable;
    public OfferOverrideFeature OfferOverride => services.OfferOverride;

    public ObservableCollection<OfferSlotViewModel> OfferSlots { get; } = [];
    public ObservableCollection<PickupViewModel> Pickups { get; } = [];

    [ObservableProperty] private string _offerText = "Nenhuma tela de escolha aberta.";
    [ObservableProperty] private string _pickupsText = "—";
    [ObservableProperty] private bool _autoScan = true;
    [ObservableProperty] private bool _isScanning;

    [RelayCommand]
    private async Task Scan()
    {
        IsScanning = true;
        try { await Task.Run(() => services.Run(services.Actions.ScanObjects())); }
        finally { IsScanning = false; }
    }

    [RelayCommand]
    private void ClearOverride()
    {
        OfferOverride.Slot1 = OfferOverride.Slot2 = OfferOverride.Slot3 = null;
    }

    public void Update(GameSnapshot? s)
    {
        if (_catalogVersion != ItemCatalog.Version)
        {
            _catalogVersion = ItemCatalog.Version; // recarregado ao conectar
            OnPropertyChanged(nameof(Catalog));
        }

        var offer = s?.Offer ?? [];
        while (OfferSlots.Count > offer.Count) OfferSlots.RemoveAt(OfferSlots.Count - 1);
        while (OfferSlots.Count < offer.Count) OfferSlots.Add(new OfferSlotViewModel(OfferSlots.Count, services));
        for (var i = 0; i < offer.Count; i++) OfferSlots[i].Current = offer[i];
        OfferText = offer.Count > 0
            ? "Tela de escolha aberta. Trocar aqui muda o item que você recebe; a tela do jogo continua mostrando o original."
            : "Nenhuma tela de escolha aberta.";

        var pickups = s?.Pickups ?? [];
        var byAddress = pickups.ToDictionary(p => p.Address);
        for (var i = Pickups.Count - 1; i >= 0; i--)
            if (!byAddress.ContainsKey(Pickups[i].Address)) Pickups.RemoveAt(i);
        foreach (var p in pickups)
        {
            var row = Pickups.FirstOrDefault(r => r.Address == p.Address);
            if (row is null) Pickups.Add(row = new PickupViewModel(p.Address, services));
            row.Current = p.Item;
        }

        PickupsText = s is not { InRun: true }
            ? "Fora de partida."
            : services.Scanner.LastScan == default
                ? "Ainda não procurado."
                : $"{pickups.Count} aug(s) no mapa · busca às {services.Scanner.LastScan:HH:mm:ss}";
    }
}
