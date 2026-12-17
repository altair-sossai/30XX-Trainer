using System.Collections.ObjectModel;
using System.Windows;

namespace Trainer30XX.Infrastructure;

/// <summary>Registro de mensagens exibido na interface; seguro para chamar de qualquer thread.</summary>
public sealed class LogService
{
    private const int MaxEntries = 300;

    public ObservableCollection<string> Entries { get; } = [];

    public void Info(string message) => Add(message);

    public void Error(string message) => Add("⚠ " + message);

    private void Add(string message)
    {
        var line = $"{DateTime.Now:HH:mm:ss}  {message}";
        var dispatcher = Application.Current?.Dispatcher;
        if (dispatcher is null || dispatcher.CheckAccess()) Insert(line);
        else dispatcher.BeginInvoke(() => Insert(line));
    }

    private void Insert(string line)
    {
        Entries.Insert(0, line);
        while (Entries.Count > MaxEntries) Entries.RemoveAt(Entries.Count - 1);
    }
}
