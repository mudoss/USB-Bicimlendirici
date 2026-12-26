using System.Windows;
using System.Windows.Media;
using Microsoft.Win32;

namespace FormatUSB;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        DispatcherUnhandledException += (_, args) =>
        {
            DarkDialogWindow.ShowDialog(MainWindow, args.Exception.Message, "USB Biçimlendirici", MessageBoxButton.OK, MessageBoxImage.Error);
            args.Handled = true;
        };

        base.OnStartup(e);
        ApplySystemAccentColor();
        SystemEvents.UserPreferenceChanged += (s, args) => Dispatcher.Invoke(ApplySystemAccentColor);
    }

    public void ApplySystemAccentColor()
    {
        try
        {
            Color accent = SystemParameters.WindowGlassColor;
            accent.A = 255;
            Color hover = Color.FromRgb(
                (byte)Math.Min(255, accent.R + 22),
                (byte)Math.Min(255, accent.G + 22),
                (byte)Math.Min(255, accent.B + 22));

            Resources["AccentBrush"] = new SolidColorBrush(accent);
            Resources["AccentHoverBrush"] = new SolidColorBrush(hover);
        }
        catch { }
    }
}
