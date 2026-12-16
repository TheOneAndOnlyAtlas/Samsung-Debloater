using Avalonia;
using UniversalSamsungDebloater.Services;

namespace UniversalSamsungDebloater;

internal static class Program
{
    public static string? ScreenshotPath { get; private set; }

    [STAThread]
    public static int Main(string[] args)
    {
        if (args.Contains("--self-test", StringComparer.OrdinalIgnoreCase))
        {
            return SelfTest.Run();
        }

        var screenshotIndex = Array.FindIndex(args, value => value.Equals("--screenshot", StringComparison.OrdinalIgnoreCase));
        if (screenshotIndex >= 0 && screenshotIndex + 1 < args.Length)
        {
            ScreenshotPath = Path.GetFullPath(args[screenshotIndex + 1]);
        }

        BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
        return 0;
    }

    public static AppBuilder BuildAvaloniaApp() =>
        AppBuilder.Configure<App>()
            .UsePlatformDetect()
            .WithInterFont()
            .LogToTrace();
}
