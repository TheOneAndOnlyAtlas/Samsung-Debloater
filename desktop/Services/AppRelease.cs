namespace UniversalSamsungDebloater.Services;

internal static class AppRelease
{
    public static string Version { get; } = GetVersion();

    private static string GetVersion()
    {
        var version = typeof(AppRelease).Assembly.GetName().Version!;
        return version.ToString(version.Build == 0 ? 2 : 3);
    }
}
