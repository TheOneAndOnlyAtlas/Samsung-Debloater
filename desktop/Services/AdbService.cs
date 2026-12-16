using System.Text.RegularExpressions;
using UniversalSamsungDebloater.Models;

namespace UniversalSamsungDebloater.Services;

public sealed partial class AdbService
{
    private readonly ProcessRunner _runner;

    public AdbService(ProcessRunner runner) => _runner = runner;

    public static bool IsValidPackageName(string value) => PackageNameRegex().IsMatch(value);
    public static bool IsValidSerial(string value) => SerialRegex().IsMatch(value);

    public static string? FindAdbPath()
    {
        var executable = OperatingSystem.IsWindows() ? "adb.exe" : "adb";
        var basePath = AppContext.BaseDirectory;
        var candidates = new[]
        {
            Path.Combine(basePath, executable),
            Path.Combine(basePath, "platform-tools", executable),
            Path.Combine(basePath, "tools", "platform-tools", executable)
        };

        foreach (var candidate in candidates)
        {
            if (File.Exists(candidate)) return Path.GetFullPath(candidate);
        }

        var path = Environment.GetEnvironmentVariable("PATH") ?? string.Empty;
        foreach (var directory in path.Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries))
        {
            try
            {
                var candidate = Path.Combine(directory.Trim(), executable);
                if (File.Exists(candidate)) return Path.GetFullPath(candidate);
            }
            catch { }
        }

        return null;
    }

    public async Task<IReadOnlyList<AdbDevice>> GetDevicesAsync(string adbPath, CancellationToken cancellationToken = default)
    {
        ValidateAdbPath(adbPath);
        var result = await _runner.RunAsync(adbPath, ["devices", "-l"], TimeSpan.FromSeconds(20), cancellationToken);
        if (result.ExitCode != 0)
        {
            throw new InvalidOperationException($"ADB device query failed: {result.CombinedOutput}");
        }

        var devices = new List<AdbDevice>();
        foreach (var rawLine in result.StandardOutput.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries))
        {
            var line = rawLine.Trim();
            if (line.StartsWith("List of devices", StringComparison.OrdinalIgnoreCase) || line.StartsWith('*')) continue;
            var match = DeviceLineRegex().Match(line);
            if (!match.Success) continue;
            var details = match.Groups[3].Value;
            var modelMatch = ModelRegex().Match(details);
            var productMatch = ProductRegex().Match(details);
            devices.Add(new AdbDevice
            {
                Serial = match.Groups[1].Value,
                State = match.Groups[2].Value,
                Model = modelMatch.Success ? modelMatch.Groups[1].Value.Replace('_', ' ') : string.Empty,
                Product = productMatch.Success ? productMatch.Groups[1].Value : string.Empty,
                Details = details
            });
        }

        return devices;
    }

    public async Task<DeviceInfo> GetDeviceInfoAsync(string adbPath, string serial, CancellationToken cancellationToken = default)
    {
        ValidateSerial(serial);
        var result = await RunAdbAsync(adbPath, serial, ["shell", "getprop"], TimeSpan.FromSeconds(20), cancellationToken);
        if (result.ExitCode != 0)
        {
            throw new InvalidOperationException($"Unable to read device properties: {result.CombinedOutput}");
        }

        var properties = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (Match match in PropertyRegex().Matches(result.StandardOutput))
        {
            properties[match.Groups[1].Value] = match.Groups[2].Value;
        }

        string Get(string key) => properties.TryGetValue(key, out var value) ? value : string.Empty;
        var manufacturer = Get("ro.product.manufacturer");
        var oneUiRaw = Get("ro.build.version.oneui");
        var salesCode = Get("ro.csc.sales_code");
        if (string.IsNullOrWhiteSpace(salesCode)) salesCode = Get("ro.boot.sales_code");

        return new DeviceInfo
        {
            Serial = serial,
            Manufacturer = manufacturer,
            IsSamsung = manufacturer.Equals("samsung", StringComparison.OrdinalIgnoreCase),
            Model = Get("ro.product.model"),
            AndroidVersion = Get("ro.build.version.release"),
            ApiLevel = Get("ro.build.version.sdk"),
            OneUiRaw = oneUiRaw,
            OneUiVersion = ParseOneUiVersion(oneUiRaw),
            SecurityPatch = Get("ro.build.version.security_patch"),
            BuildDisplay = Get("ro.build.display.id"),
            SalesCode = salesCode
        };
    }

    public async Task<PackageInventory> GetPackageInventoryAsync(string adbPath, string serial, CancellationToken cancellationToken = default)
    {
        var allTask = ListPackagesAsync(adbPath, serial, ["-u"], cancellationToken);
        var installedTask = ListPackagesAsync(adbPath, serial, [], cancellationToken);
        var disabledTask = ListPackagesAsync(adbPath, serial, ["-d"], cancellationToken);
        var systemTask = ListPackagesAsync(adbPath, serial, ["-s"], cancellationToken);
        await Task.WhenAll(allTask, installedTask, disabledTask, systemTask);
        return new PackageInventory
        {
            All = await allTask,
            Installed = await installedTask,
            Disabled = await disabledTask,
            System = await systemTask,
            ScannedAt = DateTimeOffset.UtcNow
        };
    }

    public async Task<PackageActionResult> ApplyPackageActionAsync(
        string adbPath,
        string serial,
        string package,
        string action,
        CancellationToken cancellationToken = default,
        string? currentState = null)
    {
        ValidatePackage(package);
        ProcessResult result;
        switch (action)
        {
            case PackageActions.Disable:
                result = await RunAdbAsync(adbPath, serial,
                    ["shell", "pm", "disable-user", "--user", "0", package],
                    TimeSpan.FromSeconds(30), cancellationToken);
                return CreateActionResult(package, action, result, requireSuccessWord: false);

            case PackageActions.Uninstall:
                result = await RunAdbAsync(adbPath, serial,
                    ["shell", "pm", "uninstall", "--user", "0", package],
                    TimeSpan.FromSeconds(45), cancellationToken);
                return CreateActionResult(package, action, result, requireSuccessWord: true);

            case PackageActions.Restore:
                var outputs = new List<string>();
                if (currentState is not PackageStates.Disabled and not PackageStates.Enabled)
                {
                    var install = await RunAdbAsync(adbPath, serial,
                        ["shell", "cmd", "package", "install-existing", "--user", "0", package],
                        TimeSpan.FromSeconds(45), cancellationToken);
                    outputs.Add(install.CombinedOutput);
                    if (!CommandSucceeded(install))
                    {
                        var fallback = await RunAdbAsync(adbPath, serial,
                            ["shell", "pm", "install-existing", "--user", "0", package],
                            TimeSpan.FromSeconds(45), cancellationToken);
                        outputs.Add(fallback.CombinedOutput);
                    }
                }

                var enable = await RunAdbAsync(adbPath, serial,
                    ["shell", "pm", "enable", "--user", "0", package],
                    TimeSpan.FromSeconds(30), cancellationToken);
                outputs.Add(enable.CombinedOutput);
                return new PackageActionResult
                {
                    Package = package,
                    Action = action,
                    Success = CommandSucceeded(enable),
                    Output = string.Join(" | ", outputs.Where(value => !string.IsNullOrWhiteSpace(value)))
                };

            default:
                throw new ArgumentOutOfRangeException(nameof(action), action, "Unknown package action.");
        }
    }

    public static string ParseOneUiVersion(string? rawValue)
    {
        if (string.IsNullOrWhiteSpace(rawValue)) return "Unknown";
        if (int.TryParse(rawValue.Trim(), out var number) && number >= 10000)
        {
            var major = number / 10000;
            var minor = number % 10000 / 100;
            return $"{major}.{minor}";
        }
        return rawValue.Trim();
    }

    private async Task<HashSet<string>> ListPackagesAsync(
        string adbPath,
        string serial,
        IReadOnlyList<string> options,
        CancellationToken cancellationToken)
    {
        var arguments = new List<string> { "shell", "pm", "list", "packages" };
        arguments.AddRange(options);
        arguments.AddRange(["--user", "0"]);
        var result = await RunAdbAsync(adbPath, serial, arguments, TimeSpan.FromSeconds(60), cancellationToken);
        if (result.ExitCode != 0)
        {
            arguments = ["shell", "pm", "list", "packages"];
            arguments.AddRange(options);
            result = await RunAdbAsync(adbPath, serial, arguments, TimeSpan.FromSeconds(60), cancellationToken);
        }
        if (result.ExitCode != 0)
        {
            throw new InvalidOperationException($"Unable to query device packages: {result.CombinedOutput}");
        }

        var packages = new HashSet<string>(StringComparer.Ordinal);
        foreach (var rawLine in result.StandardOutput.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries))
        {
            var value = rawLine.Trim();
            if (value.StartsWith("package:", StringComparison.Ordinal)) value = value[8..].Trim();
            if (IsValidPackageName(value)) packages.Add(value);
        }
        return packages;
    }

    private Task<ProcessResult> RunAdbAsync(
        string adbPath,
        string serial,
        IEnumerable<string> arguments,
        TimeSpan timeout,
        CancellationToken cancellationToken)
    {
        ValidateAdbPath(adbPath);
        ValidateSerial(serial);
        return _runner.RunAsync(adbPath, new[] { "-s", serial }.Concat(arguments), timeout, cancellationToken);
    }

    private static PackageActionResult CreateActionResult(string package, string action, ProcessResult result, bool requireSuccessWord)
    {
        var success = CommandSucceeded(result) && (!requireSuccessWord || result.CombinedOutput.Contains("Success", StringComparison.OrdinalIgnoreCase));
        return new PackageActionResult { Package = package, Action = action, Success = success, Output = result.CombinedOutput };
    }

    private static bool CommandSucceeded(ProcessResult result) =>
        !result.TimedOut &&
        result.ExitCode == 0 &&
        !CommandFailureRegex().IsMatch(result.CombinedOutput);

    private static void ValidateAdbPath(string adbPath)
    {
        if (string.IsNullOrWhiteSpace(adbPath) || !File.Exists(adbPath))
            throw new FileNotFoundException("ADB was not found. Select the adb executable from Android Platform-Tools.", adbPath);
    }

    private static void ValidateSerial(string serial)
    {
        if (!IsValidSerial(serial)) throw new ArgumentException("The ADB device serial is invalid.", nameof(serial));
    }

    private static void ValidatePackage(string package)
    {
        if (!IsValidPackageName(package)) throw new ArgumentException("The Android package name is invalid.", nameof(package));
    }

    [GeneratedRegex("^[A-Za-z0-9_]+(?:\\.[A-Za-z0-9_]+)+$", RegexOptions.CultureInvariant)]
    private static partial Regex PackageNameRegex();

    [GeneratedRegex("^[A-Za-z0-9._:-]+$", RegexOptions.CultureInvariant)]
    private static partial Regex SerialRegex();

    [GeneratedRegex("^(\\S+)\\s+(device|unauthorized|offline|recovery|sideload)(?:\\s+(.*))?$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex DeviceLineRegex();

    [GeneratedRegex("(?:^|\\s)model:(\\S+)", RegexOptions.CultureInvariant)]
    private static partial Regex ModelRegex();

    [GeneratedRegex("(?:^|\\s)product:(\\S+)", RegexOptions.CultureInvariant)]
    private static partial Regex ProductRegex();

    [GeneratedRegex("^\\[([^]]+)]\\s*:\\s*\\[([^]]*)]", RegexOptions.Multiline | RegexOptions.CultureInvariant)]
    private static partial Regex PropertyRegex();

    [GeneratedRegex("^\\s*(failure|error:|unknown package|exception)", RegexOptions.IgnoreCase | RegexOptions.Multiline | RegexOptions.CultureInvariant)]
    private static partial Regex CommandFailureRegex();
}

public static class PackageActions
{
    public const string Disable = "Disable";
    public const string Uninstall = "Uninstall";
    public const string Restore = "Restore";
}
