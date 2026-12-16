using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Avalonia.Media.Imaging;
using Avalonia.Threading;

namespace UniversalSamsungDebloater;

public partial class App : Application
{
    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            var window = new MainWindow();
            desktop.MainWindow = window;

            if (!string.IsNullOrWhiteSpace(Program.ScreenshotPath))
            {
                window.Opened += async (_, _) =>
                {
                    await Task.Delay(1200);
                    try
                    {
                        var width = Math.Max(1, (int)Math.Ceiling(window.Bounds.Width));
                        var height = Math.Max(1, (int)Math.Ceiling(window.Bounds.Height));
                        using var bitmap = new RenderTargetBitmap(new Avalonia.PixelSize(width, height));
                        bitmap.Render(window);
                        bitmap.Save(Program.ScreenshotPath!, PngBitmapEncoderOptions.Default);
                    }
                    finally
                    {
                        Dispatcher.UIThread.Post(() => desktop.Shutdown());
                    }
                };
            }
        }

        base.OnFrameworkInitializationCompleted();
    }
}
