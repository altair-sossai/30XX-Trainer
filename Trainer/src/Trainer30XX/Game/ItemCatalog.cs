using System.Reflection;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Trainer30XX.Game;

/// <summary>Item do jogo (aug, core, arma, power...), com textos em inglês e português e ícone.</summary>
public sealed record ItemInfo(
    int Id, string Key, string Name, string Description, string NamePt, string DescriptionPt, string? IconPath)
{
    /// <summary>Nome em português, com o original em inglês quando for diferente.</summary>
    public string DisplayName => NamePt.Equals(Name, StringComparison.OrdinalIgnoreCase) ? Name : $"{NamePt} ({Name})";

    public string Tooltip => $"{DescriptionPt}\n{Description}\n\nID {Id} · {Key}".Trim();

    public bool HasText => Name.Length > 0 && Name != "~";

    public override string ToString() => DisplayName;
}

/// <summary>
/// Catálogo de itens: IDs internos vêm de <c>itemids.json</c> (extraído do executável);
/// nomes e descrições vêm do <c>data/c.bin</c> do jogo instalado; ícones de <c>img/Icons/seq</c>.
/// </summary>
public static partial class ItemCatalog
{
    private static readonly string[] IconPrefixes =
    [
        "item_", "core_", "ninapower_", "ninaprimary_", "ninaweapon_", "prototype_", "aceprimary_", "acetech_",
        "dallyweapon_", "dallybell_", "component_", "",
    ];

    private static Dictionary<int, ItemInfo> _byId = [];

    /// <summary>Itens com nome, em ordem alfabética (para listas de escolha).</summary>
    public static IReadOnlyList<ItemInfo> Selectable { get; private set; } = [];

    public static string? GameDirectory { get; private set; }

    /// <summary>Muda a cada recarga (para a interface trocar as listas só quando precisa).</summary>
    public static int Version { get; private set; }

    public static ItemInfo Get(int id) => _byId.TryGetValue(id, out var item)
        ? item
        : new ItemInfo(id, $"#{id}", $"Item #{id}", "", $"Item #{id}", "", null);

    /// <summary>Carrega (ou recarrega) o catálogo usando a pasta do jogo; sem pasta, só os nomes internos.</summary>
    public static void Load(string? gameDirectory)
    {
        var ids = LoadIds();
        var rows = gameDirectory is null ? [] : LoadTexts(Path.Combine(gameDirectory, "data", "c.bin"));
        var icons = gameDirectory is null ? [] : LoadIcons(Path.Combine(gameDirectory, "img", "Icons", "seq"));

        var byId = new Dictionary<int, ItemInfo>();
        foreach (var (key, id) in ids)
        {
            rows.TryGetValue(key, out var row);
            var name = row?.Name ?? key;
            var item = new ItemInfo(id, key, name, row?.Description ?? "", row?.NamePt is { Length: > 0 } pt ? pt : name,
                row?.DescriptionPt ?? "", FindIcon(icons, key, name));
            // Vários nomes internos podem compartilhar um ID; fica o que tem texto no c.bin.
            if (!byId.TryGetValue(id, out var existing) || (row is not null && existing.Key == existing.Name))
                byId[id] = item;
        }

        _byId = byId;
        GameDirectory = gameDirectory;
        Version++;
        Selectable = byId.Values.Where(i => i.HasText && i.Key != i.Name)
            .OrderBy(i => i.NamePt, StringComparer.CurrentCultureIgnoreCase).ToList();
    }

    private static Dictionary<string, int> LoadIds()
    {
        using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("Trainer30XX.itemids.json")
                           ?? throw new InvalidOperationException("Recurso itemids.json ausente.");
        return JsonSerializer.Deserialize<Dictionary<string, int>>(stream) ?? [];
    }

    private sealed record TextRow(string Name, string Description, string NamePt, string DescriptionPt);

    private static Dictionary<string, TextRow> LoadTexts(string path)
    {
        var result = new Dictionary<string, TextRow>(StringComparer.Ordinal);
        if (!File.Exists(path)) return result;

        var lines = File.ReadAllLines(path, Encoding.UTF8);
        if (lines.Length == 0) return result;
        var header = lines[0].Split('|');
        int Col(string name) => Array.IndexOf(header, name);
        int name = Col("itemfullname"), desc = Col("itemshortdesc"), namePt = Col("portuguesename"), descPt = Col("portuguesedesc");
        if (name < 0 || desc < 0) return result;

        foreach (var line in lines.Skip(1))
        {
            var parts = line.Split('|');
            if (parts.Length < header.Length || parts[0].Length == 0 || result.ContainsKey(parts[0])) continue;
            string At(int i) => i >= 0 ? parts[i].Replace('#', '\n').Trim() : "";
            result[parts[0]] = new TextRow(At(name), At(desc), At(namePt), At(descPt));
        }
        return result;
    }

    private static Dictionary<string, string> LoadIcons(string root)
    {
        var result = new Dictionary<string, string>(StringComparer.Ordinal);
        if (!Directory.Exists(root)) return result;
        foreach (var file in Directory.EnumerateFiles(root, "*.png", SearchOption.AllDirectories)
                     .OrderBy(f => f.Count(c => c == Path.DirectorySeparatorChar)))
            result.TryAdd(Path.GetFileNameWithoutExtension(file).ToLowerInvariant(), file);
        return result;
    }

    private static string? FindIcon(Dictionary<string, string> icons, string key, string name)
    {
        if (icons.Count == 0) return null;
        var k = key.ToLowerInvariant();
        if (icons.TryGetValue(k, out var direct)) return direct;

        var candidates = new[]
        {
            Normalize(name), Normalize(PossessiveS().Replace(name, "")), Normalize(k), Normalize(k.Replace("pickup_", "")),
        }.Distinct().ToArray();

        foreach (var prefix in IconPrefixes)
            foreach (var c in candidates)
                if (icons.TryGetValue(prefix + c, out var path)) return path;
        return null;
    }

    private static string Normalize(string s) => NonAlphanumeric().Replace(s.ToLowerInvariant(), "");

    [GeneratedRegex("[^a-z0-9]")]
    private static partial Regex NonAlphanumeric();

    [GeneratedRegex(@"'s\b")]
    private static partial Regex PossessiveS();
}
