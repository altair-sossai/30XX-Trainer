using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows.Data;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Trainer30XX.Features;
using Trainer30XX.Game;

namespace Trainer30XX.ViewModels;

/// <summary>Um item da grade de "Adicionar": clicar entrega a quantidade do multiplicador; mostra quantos você tem.</summary>
public sealed partial class AddTileViewModel(ItemInfo item, Func<AddTileViewModel, Task> give) : ObservableObject
{
    public ItemInfo Item { get; } = item;

    [ObservableProperty] [NotifyPropertyChangedFor(nameof(OwnedText), nameof(HasOwned))] private int _owned;
    [ObservableProperty] private bool _isBusy;

    public string OwnedText => $"×{Owned}";
    public bool HasOwned => Owned > 0;

    [RelayCommand]
    private Task Give() => give(this);
}

/// <summary>Inventário: grade para adicionar augs/cores com um clique, build completa, sucata e multiplicador.</summary>
public sealed partial class InventoryViewModel : ObservableObject
{
    private readonly TrainerServices _services;
    private int _catalogVersion = -1;

    public InventoryViewModel(TrainerServices services)
    {
        _services = services;
        CoreView = CollectionViewSource.GetDefaultView(CoreTiles);
        AugView = CollectionViewSource.GetDefaultView(AugTiles);
        CoreView.Filter = AugView.Filter = o => Matches((AddTileViewModel)o);
    }

    public AugMultiplierFeature Multiplier => _services.AugMultiplier;

    public ObservableCollection<AddTileViewModel> CoreTiles { get; } = [];
    public ObservableCollection<AddTileViewModel> AugTiles { get; } = [];
    public ICollectionView CoreView { get; }
    public ICollectionView AugView { get; }

    /// <summary>Quantas unidades cada clique entrega.</summary>
    [ObservableProperty] private double _clickCount = 1;
    [ObservableProperty] private string _filter = "";
    [ObservableProperty] private bool _onlyOwned;
    [ObservableProperty] private string _coresTitle = "Cores";
    [ObservableProperty] private string _augsTitle = "Augs";

    [ObservableProperty] private string _scrapText = "—";
    [ObservableProperty] private double _scrapInput = 20;

    [ObservableProperty] private double _buildCount = 50;
    [ObservableProperty] private string _buildStatus = "";
    [ObservableProperty] private bool _isBuilding;

    [ObservableProperty] private string _extraCopiesText = "—";
    [ObservableProperty] private double _nextCopies = 3;

    partial void OnFilterChanged(string value) => RefreshViews();
    partial void OnOnlyOwnedChanged(bool value) => RefreshViews();

    private void RefreshViews()
    {
        CoreView.Refresh();
        AugView.Refresh();
    }

    private bool Matches(AddTileViewModel tile) =>
        (!OnlyOwned || tile.Owned > 0) &&
        (Filter.Length == 0 ||
         tile.Item.DisplayName.Contains(Filter, StringComparison.OrdinalIgnoreCase) ||
         tile.Item.Key.Contains(Filter, StringComparison.OrdinalIgnoreCase));

    private async Task GiveTile(AddTileViewModel tile)
    {
        if (tile.IsBusy) return;
        tile.IsBusy = true;
        try
        {
            var count = (int)ClickCount;
            await Task.Run(() => _services.Run(_services.Giver.Give(tile.Item, count)));
        }
        finally
        {
            tile.IsBusy = false;
        }
    }

    [RelayCommand]
    private Task SetScrap() => Task.Run(() =>
        _services.Run(_services.Giver.SetAugCount(ItemCatalog.Get(GameIds.Scrapbits), (int)ScrapInput)));

    /// <summary>Build completa da Nina: augs úteis ×N, um de cada core, beams ×5, blessings e augments de power.</summary>
    [RelayCommand]
    private async Task ApplyBuild()
    {
        if (IsBuilding) return;
        IsBuilding = true;
        try
        {
            var plan = BuildPlanner.NinaFullBuild((int)BuildCount);
            var progress = new Progress<string>(text => BuildStatus = text);
            await Task.Run(() => _services.Run(_services.Giver.ApplyBuild(plan, progress)));
            BuildStatus = $"Plano com {plan.Count} itens concluído. Detalhes no Registro.";
        }
        finally
        {
            IsBuilding = false;
        }
    }

    [RelayCommand]
    private Task SetNextCopies() => Task.Run(() => _services.Run(_services.Actions.SetNextAugCopies((int)NextCopies)));

    public void Update(GameSnapshot? s)
    {
        if (_catalogVersion != ItemCatalog.Version) RebuildTiles();

        var owned = new Dictionary<int, int>();
        foreach (var stack in s?.Augs ?? []) owned[stack.Item.Id] = stack.Count;
        foreach (var core in s?.Cores ?? []) owned[core.Id] = owned.GetValueOrDefault(core.Id) + 1;
        var changed = false;
        foreach (var tile in CoreTiles.Concat(AugTiles))
        {
            var n = owned.GetValueOrDefault(tile.Item.Id);
            if (tile.Owned == n) continue;
            changed |= (tile.Owned > 0) != (n > 0);
            tile.Owned = n;
        }
        if (changed && OnlyOwned) RefreshViews();

        var inRun = s is { InRun: true };
        CoresTitle = inRun ? $"Cores · você tem {s!.Cores.Count}" : "Cores";
        AugsTitle = inRun ? $"Augs · você tem {s!.Augs.Sum(a => a.Count)}" : "Augs";
        ScrapText = inRun ? owned.GetValueOrDefault(GameIds.Scrapbits).ToString() : "—";
        ExtraCopiesText = inRun
            ? s!.ExtraCopies > 0 ? $"O próximo aug acumulável virá ×{s.ExtraCopies + 1}." : "Sem cópias extras pendentes."
            : "—";
    }

    /// <summary>Só itens com ícone: cores (canhões e peças) e augs; o que não tem ícone não aparece no jogo.</summary>
    private void RebuildTiles()
    {
        _catalogVersion = ItemCatalog.Version;
        CoreTiles.Clear();
        AugTiles.Clear();
        foreach (var item in ItemCatalog.Selectable.Where(i => i.IconPath is not null).OrderBy(i => i.DisplayName))
        {
            var type = ItemGiver.PickupType(item.Id);
            if (type == 8) CoreTiles.Add(new AddTileViewModel(item, GiveTile));
            else if (type == 1) AugTiles.Add(new AddTileViewModel(item, GiveTile));
        }
    }

    internal static void Sync<T>(ObservableCollection<T> target, IReadOnlyList<T> source)
    {
        if (target.SequenceEqual(source)) return;
        target.Clear();
        foreach (var item in source) target.Add(item);
    }
}
