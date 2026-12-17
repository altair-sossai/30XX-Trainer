using Trainer30XX.Memory;
using Off = Trainer30XX.Game.GameOffsets;

namespace Trainer30XX.Game;

/// <summary>
/// Visão de curta duração do jogo: resolve os ponteiros sob demanda e guarda em cache
/// só durante a vida do contexto (o jogador muda a cada partida).
/// </summary>
public sealed class GameContext(ProcessMemory memory, nint moduleBase)
{
    private nint? _player;

    public ProcessMemory Memory { get; } = memory;
    public nint ModuleBase { get; } = moduleBase;

    /// <summary>Endereço de um valor estático do 30XX.exe.</summary>
    public nint Static(int rva) => ModuleBase + rva;

    /// <summary><c>sPlayer</c> do jogador 1, ou 0 fora de partida.</summary>
    public nint Player => _player ??= ResolvePlayer();

    public bool InRun => Player != 0;

    public int ReadInt(int rva) => Memory.Read<int>(Static(rva));

    public int Nuts => ReadInt(Off.Static.NutsGained) - ReadInt(Off.Static.NutsSpent);

    public void SetNuts(int value) =>
        Memory.Write(Static(Off.Static.NutsGained), ReadInt(Off.Static.NutsSpent) + Math.Max(0, value));

    /// <summary>Lê os inteiros de um <c>std::vector</c> (um a cada <paramref name="stride"/> bytes).</summary>
    public List<int> ReadIntVector(nint vector, int stride = 4, int maxItems = 512)
    {
        var (first, count) = VectorBounds(vector, stride, maxItems);
        if (count == 0) return [];
        var raw = Memory.ReadBytes(first, count * stride);
        var result = new List<int>(count);
        for (var i = 0; i < count; i++) result.Add(BitConverter.ToInt32(raw, i * stride));
        return result;
    }

    /// <summary>Início e número de elementos de um <c>std::vector</c>; (0, 0) se vazio ou inválido.</summary>
    public (nint First, int Count) VectorBounds(nint vector, int stride, int maxItems = 512)
    {
        var first = Memory.ReadPointer(vector + Off.Vector.First);
        var last = Memory.ReadPointer(vector + Off.Vector.Last);
        if (first == 0 || last < first) return (0, 0);
        var count = (int)((last - first) / stride);
        return count is > 0 && count <= maxItems ? (first, count) : (0, 0);
    }

    private nint ResolvePlayer()
    {
        var player = Memory.ReadPointer(Static(Off.Static.PlayerPointer));
        if (player == 0) return 0;
        // Fora de partida o ponteiro pode sobrar apontando para lixo: exige vida máxima plausível.
        return Memory.TryRead(player + Off.Unit.MaxHp, out int maxHp) && maxHp is > 0 and < 100_000_00 ? player : 0;
    }
}
