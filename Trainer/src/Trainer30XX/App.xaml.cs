using System.Globalization;
using System.Windows;
using System.Windows.Markup;
using Trainer30XX.ViewModels;
using Trainer30XX.Views;

namespace Trainer30XX;

public partial class App : Application
{
    private MainViewModel? _viewModel;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        // Diagnóstico sem interface: Trainer30XX.exe --selftest <arquivo-de-relatório>
        if (e.Args.Length >= 2 && e.Args[0] == "--selftest")
        {
            Shutdown(Infrastructure.SelfTest.Run(e.Args[1]));
            return;
        }

        // Diagnóstico: Trainer30XX.exe --cave <arquivo> grava o código do desvio montado em 0x10000000
        if (e.Args.Length >= 2 && e.Args[0] == "--cave")
        {
            File.WriteAllBytes(e.Args[1], Injection.GameHook.BuildForInspection(0x10000000, 0x10100000));
            Shutdown(0);
            return;
        }

        // Build: Trainer30XX.exe --build <quantidade> <relatório> [--apply]  (sem --apply só lista o plano)
        if (e.Args.Length >= 3 && e.Args[0] == "--build")
        {
            Shutdown(Infrastructure.SelfTest.RunBuild(int.Parse(e.Args[1]), e.Args[2], e.Args.Contains("--apply")));
            return;
        }

        // Teste de entrega: Trainer30XX.exe --give <id> <quantidade> <arquivo-de-relatório>
        if (e.Args.Length >= 4 && e.Args[0] == "--give")
        {
            Shutdown(Infrastructure.SelfTest.RunGive(int.Parse(e.Args[1]), int.Parse(e.Args[2]), e.Args[3]));
            return;
        }

        // Números nos bindings seguem a cultura do usuário.
        FrameworkElement.LanguageProperty.OverrideMetadata(
            typeof(FrameworkElement),
            new FrameworkPropertyMetadata(XmlLanguage.GetLanguage(CultureInfo.CurrentCulture.IetfLanguageTag)));

        _viewModel = new MainViewModel(new TrainerServices());
        var window = new MainWindow { DataContext = _viewModel };
        window.Show();

        // Diagnóstico visual: Trainer30XX.exe --shots <pasta>
        if (e.Args.Length >= 2 && e.Args[0] == "--shots")
            Infrastructure.WindowShots.Capture(window, e.Args[1], Shutdown);
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _viewModel?.Dispose(); // desliga os recursos e devolve os valores originais ao jogo
        base.OnExit(e);
    }
}
