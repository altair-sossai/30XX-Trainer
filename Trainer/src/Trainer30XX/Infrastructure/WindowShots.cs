using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using MahApps.Metro.Controls;

namespace Trainer30XX.Infrastructure;

/// <summary>
/// Diagnóstico visual (<c>--shots pasta</c>): renderiza cada aba da janela do próprio trainer em PNG.
/// Só captura esta janela, nunca a tela inteira.
/// </summary>
public static class WindowShots
{
    public static void Capture(MetroWindow window, string folder, Action done)
    {
        System.IO.Directory.CreateDirectory(folder);
        var tabs = FindTabs(window);
        var index = 0;

        var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(1500) };
        timer.Tick += (_, _) =>
        {
            if (index >= tabs.Items.Count)
            {
                timer.Stop();
                done();
                return;
            }

            tabs.SelectedIndex = index;
            window.UpdateLayout();
            // pequena espera para o painel receber dados antes de renderizar
            Dispatcher.CurrentDispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle, () =>
            {
                var header = ((TabItem)tabs.Items[index]).Header?.ToString() ?? $"tab{index}";
                Save(window, System.IO.Path.Combine(folder, $"{index + 1}-{header}.png"));
                index++;
            });
        };
        timer.Start();
    }

    private static TabControl FindTabs(DependencyObject root)
    {
        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(root); i++)
        {
            var child = VisualTreeHelper.GetChild(root, i);
            if (child is TabControl tc) return tc;
            var nested = FindTabsOrNull(child);
            if (nested is not null) return nested;
        }
        throw new InvalidOperationException("TabControl não encontrado.");
    }

    private static TabControl? FindTabsOrNull(DependencyObject root)
    {
        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(root); i++)
        {
            var child = VisualTreeHelper.GetChild(root, i);
            if (child is TabControl tc) return tc;
            var nested = FindTabsOrNull(child);
            if (nested is not null) return nested;
        }
        return null;
    }

    private static void Save(FrameworkElement element, string path)
    {
        var dpi = VisualTreeHelper.GetDpi(element);
        var width = (int)(element.ActualWidth * dpi.DpiScaleX);
        var height = (int)(element.ActualHeight * dpi.DpiScaleY);
        var bitmap = new RenderTargetBitmap(width, height, dpi.PixelsPerInchX, dpi.PixelsPerInchY, PixelFormats.Pbgra32);
        bitmap.Render(element);
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(bitmap));
        using var stream = System.IO.File.Create(path);
        encoder.Save(stream);
    }
}
