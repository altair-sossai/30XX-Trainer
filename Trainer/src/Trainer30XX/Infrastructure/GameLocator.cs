using System.Diagnostics;
using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace Trainer30XX.Infrastructure;

/// <summary>Descobre a pasta de instalação do 30XX (processo em execução ou bibliotecas da Steam).</summary>
public static partial class GameLocator
{
    private const string Marker = @"data\c.bin";

    public static string? Find()
    {
        try
        {
            using var running = Process.GetProcessesByName(Game.GameOffsets.ProcessName).FirstOrDefault();
            var fromProcess = Path.GetDirectoryName(running?.MainModule?.FileName);
            if (IsGameDir(fromProcess)) return fromProcess;
        }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException)
        {
            // sem acesso ao processo: tenta pela Steam
        }

        var steam = Registry.GetValue(@"HKEY_CURRENT_USER\Software\Valve\Steam", "SteamPath", null) as string;
        if (steam is null) return null;

        var libraries = new List<string> { steam };
        var vdf = Path.Combine(steam, "steamapps", "libraryfolders.vdf");
        if (File.Exists(vdf))
            libraries.AddRange(LibraryPath().Matches(File.ReadAllText(vdf)).Select(m => m.Groups[1].Value.Replace(@"\\", @"\")));

        return libraries.Select(l => Path.Combine(l, "steamapps", "common", "30XX")).FirstOrDefault(IsGameDir);
    }

    private static bool IsGameDir(string? dir) => dir is not null && File.Exists(Path.Combine(dir, Marker));

    [GeneratedRegex("\"path\"\\s+\"([^\"]+)\"")]
    private static partial Regex LibraryPath();
}
