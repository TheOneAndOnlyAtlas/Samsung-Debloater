namespace UniversalSamsungDebloater.Models;

public sealed class AdbDevice
{
    public string Serial { get; set; } = string.Empty;
    public string State { get; set; } = string.Empty;
    public string Model { get; set; } = string.Empty;
    public string Product { get; set; } = string.Empty;
    public string Details { get; set; } = string.Empty;

    public string Display => string.IsNullOrWhiteSpace(Model)
        ? $"{Serial}  [{State}]"
        : $"{Model}  [{State}]  {Serial}";

    public override string ToString() => Display;
}

public sealed class DeviceInfo
{
    public string Serial { get; set; } = string.Empty;
    public string Manufacturer { get; set; } = string.Empty;
    public bool IsSamsung { get; set; }
    public string Model { get; set; } = string.Empty;
    public string AndroidVersion { get; set; } = string.Empty;
    public string ApiLevel { get; set; } = string.Empty;
    public string OneUiRaw { get; set; } = string.Empty;
    public string OneUiVersion { get; set; } = "Unknown";
    public string SecurityPatch { get; set; } = string.Empty;
    public string BuildDisplay { get; set; } = string.Empty;
    public string SalesCode { get; set; } = string.Empty;
}

public sealed class PackageInventory
{
    public HashSet<string> All { get; init; } = new(StringComparer.Ordinal);
    public HashSet<string> Installed { get; init; } = new(StringComparer.Ordinal);
    public HashSet<string> Disabled { get; init; } = new(StringComparer.Ordinal);
    public HashSet<string> System { get; init; } = new(StringComparer.Ordinal);
    public DateTimeOffset ScannedAt { get; init; } = DateTimeOffset.UtcNow;

    public string GetState(string package) =>
        !All.Contains(package) ? PackageStates.Absent :
        !Installed.Contains(package) ? PackageStates.Uninstalled :
        Disabled.Contains(package) ? PackageStates.Disabled :
        PackageStates.Enabled;
}

public static class PackageStates
{
    public const string Enabled = "Enabled";
    public const string Disabled = "Disabled";
    public const string Uninstalled = "Uninstalled for user 0";
    public const string Absent = "Absent";
    public const string NotScanned = "Not scanned";
}
