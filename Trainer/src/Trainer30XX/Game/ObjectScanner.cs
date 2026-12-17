using System.Runtime.InteropServices;
using Off = Trainer30XX.Game.GameOffsets;

namespace Trainer30XX.Game;

/// <summary>Objeto do jogo achado no heap pela vtable.</summary>
public readonly record struct FoundObject(nint Address, string Class);

/// <summary>
/// Acha objetos vivos (itens no mapa, bosses) varrendo o heap atrás do ponteiro da vtable de cada classe.
/// A varredura lê ~1,5 GB, por isso é feita sob demanda; entre varreduras, os endereços são revalidados.
/// </summary>
public sealed class ObjectScanner
{
    private const int ChunkSize = 4 << 20;

    private readonly Dictionary<long, string> _classes = new();

    public ObjectScanner()
    {
        _classes[Off.VTable.Pickup] = "Pickup";
        foreach (var (rva, name) in Off.VTable.Bosses) _classes[rva] = name;
    }

    public IReadOnlyList<FoundObject> Found { get; private set; } = [];
    public DateTime LastScan { get; private set; }

    public IReadOnlyList<FoundObject> Scan(GameContext ctx)
    {
        var vtables = _classes.ToDictionary(kv => (long)ctx.ModuleBase + kv.Key, kv => kv.Value);
        long min = vtables.Keys.Min(), max = vtables.Keys.Max();
        var result = new List<FoundObject>();
        var buffer = new byte[ChunkSize];

        foreach (var region in ctx.Memory.EnumerateHeapRegions())
        {
            for (long offset = 0; offset < region.Size; offset += ChunkSize)
            {
                var length = (int)Math.Min(ChunkSize, region.Size - offset);
                var span = buffer.AsSpan(0, length);
                var start = region.Address + (nint)offset;
                if (!ctx.Memory.TryReadInto(start, span)) continue;

                var words = MemoryMarshal.Cast<byte, long>(span);
                for (var i = 0; i < words.Length; i++)
                {
                    var w = words[i];
                    if (w < min || w > max || !vtables.TryGetValue(w, out var name)) continue;
                    result.Add(new FoundObject(start + i * 8, name));
                }
            }
        }

        Found = result;
        LastScan = DateTime.Now;
        return result;
    }

    /// <summary>Objetos da última varredura que ainda têm a mesma vtable (não foram destruídos).</summary>
    public IReadOnlyList<FoundObject> Alive(GameContext ctx)
    {
        var vtables = _classes.ToDictionary(kv => kv.Value, kv => (nint)((long)ctx.ModuleBase + kv.Key));
        return Found.Where(o => ctx.Memory.TryRead(o.Address, out nint vt) && vt == vtables[o.Class]).ToList();
    }

    public void Clear() => Found = [];
}
