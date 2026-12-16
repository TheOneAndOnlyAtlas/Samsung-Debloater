using System.Text.Json;
using UniversalSamsungDebloater.Models;

namespace UniversalSamsungDebloater.Services;

public sealed class OperationStorage
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        WriteIndented = true
    };

    public string RootDirectory { get; }
    public string LogDirectory => Path.Combine(RootDirectory, "logs");
    public string BackupDirectory => Path.Combine(RootDirectory, "backups");

    public OperationStorage()
    {
        var localData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        if (string.IsNullOrWhiteSpace(localData)) localData = AppContext.BaseDirectory;
        RootDirectory = Path.Combine(localData, "UniversalSamsungDebloater");
    }

    public async Task<string> SaveSnapshotAsync(DeviceInfo device, PackageInventory inventory, CatalogDocument catalog)
    {
        Directory.CreateDirectory(BackupDirectory);
        var matched = catalog.Packages
            .Select(package => new
            {
                package = package.Package,
                state = inventory.GetState(package.Package),
                category = package.Category,
                risk = package.Risk
            })
            .Where(item => item.state != PackageStates.Absent)
            .ToList();

        var document = new
        {
            createdAt = DateTimeOffset.UtcNow,
            device,
            catalogPackageCount = catalog.PackageCount,
            matchedPackages = matched
        };
        var path = Path.Combine(BackupDirectory, $"snapshot-{SafeName(device.Serial)}-{DateTime.Now:yyyyMMdd-HHmmss}.json");
        await using var stream = File.Create(path);
        await JsonSerializer.SerializeAsync(stream, document, JsonOptions);
        return path;
    }

    public async Task<string> SaveOperationAsync(
        DeviceInfo device,
        string requestedAction,
        IEnumerable<OperationEntry> entries,
        string? undoOf = null)
    {
        Directory.CreateDirectory(LogDirectory);
        var document = new OperationLog
        {
            Device = device,
            RequestedAction = requestedAction,
            UndoOf = undoOf,
            Entries = entries.ToList()
        };
        var path = Path.Combine(LogDirectory, $"operation-{SafeName(device.Serial)}-{DateTime.Now:yyyyMMdd-HHmmss-fff}.json");
        await using var stream = File.Create(path);
        await JsonSerializer.SerializeAsync(stream, document, JsonOptions);
        return path;
    }

    public async Task<StoredOperation?> GetLatestUndoableAsync(string serial)
    {
        if (!Directory.Exists(LogDirectory)) return null;
        var files = new DirectoryInfo(LogDirectory).GetFiles("operation-*.json")
            .OrderByDescending(file => file.LastWriteTimeUtc)
            .ToList();
        var documents = new List<StoredOperation>();
        foreach (var file in files)
        {
            try
            {
                await using var stream = file.OpenRead();
                var log = await JsonSerializer.DeserializeAsync<OperationLog>(stream, JsonOptions);
                if (log is not null) documents.Add(new StoredOperation(file.FullName, log));
            }
            catch { }
        }

        var undone = documents
            .Where(item => item.Log.RequestedAction == "Undo" && !string.IsNullOrWhiteSpace(item.Log.UndoOf))
            .Select(item => item.Log.UndoOf!)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        return documents.FirstOrDefault(item =>
            item.Log.RequestedAction != "Undo" &&
            item.Log.Device.Serial == serial &&
            !undone.Contains(Path.GetFileName(item.Path)));
    }

    private static string SafeName(string value) =>
        string.Concat(value.Select(character => char.IsLetterOrDigit(character) || character is '.' or '_' or '-' ? character : '_'));
}
