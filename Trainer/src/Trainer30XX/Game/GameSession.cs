using System.Diagnostics;
using Trainer30XX.Memory;

namespace Trainer30XX.Game;

/// <summary>Gerencia a conexão com o processo do jogo (detecção, anexação e perda de conexão).</summary>
public sealed class GameSession : IDisposable
{
    private nint _moduleBase;

    public ProcessMemory Memory { get; } = new();
    public bool IsConnected => Memory.IsAttached && _moduleBase != 0;
    public int ProcessId => Memory.ProcessId;
    public string? LastError { get; private set; }

    /// <summary>Pasta de instalação do jogo em execução (para ler c.bin e os ícones).</summary>
    public string? GameDirectory { get; private set; }

    public event Action<bool>? ConnectionChanged;

    /// <summary>Tenta conectar (ou confirma que a conexão continua válida). Chamar periodicamente.</summary>
    public bool EnsureConnected()
    {
        if (IsConnected && IsProcessAlive()) return true;
        if (Memory.IsAttached) Disconnect();

        try
        {
            var process = Process.GetProcessesByName(GameOffsets.ProcessName).FirstOrDefault();
            if (process is null)
            {
                LastError = "Jogo não encontrado. Abra o 30XX.";
                return false;
            }

            var module = process.MainModule;
            if (module is null || !module.ModuleName.Equals(GameOffsets.Module, StringComparison.OrdinalIgnoreCase))
            {
                LastError = "Jogo ainda carregando.";
                return false;
            }

            Memory.Attach(process);
            _moduleBase = module.BaseAddress;
            GameDirectory = Path.GetDirectoryName(module.FileName);
            LastError = null;
            ConnectionChanged?.Invoke(true);
            return true;
        }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException)
        {
            LastError = ex.Message;
            return false;
        }
    }

    public GameContext? CreateContext() => IsConnected ? new GameContext(Memory, _moduleBase) : null;

    public void Disconnect()
    {
        var wasConnected = IsConnected;
        Memory.Detach();
        _moduleBase = 0;
        if (wasConnected) ConnectionChanged?.Invoke(false);
    }

    private bool IsProcessAlive()
    {
        try
        {
            using var p = Process.GetProcessById(Memory.ProcessId);
            return !p.HasExited;
        }
        catch (ArgumentException)
        {
            return false;
        }
    }

    public void Dispose() => Disconnect();
}
