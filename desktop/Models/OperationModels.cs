namespace UniversalSamsungDebloater.Models;

public sealed class PackageActionResult
{
    public string Package { get; set; } = string.Empty;
    public string Action { get; set; } = string.Empty;
    public bool Success { get; set; }
    public string Output { get; set; } = string.Empty;
}

public sealed class OperationEntry
{
    public string Package { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string PreviousState { get; set; } = string.Empty;
    public string Action { get; set; } = string.Empty;
    public bool Success { get; set; }
    public string Output { get; set; } = string.Empty;
}

public sealed class OperationLog
{
    public int SchemaVersion { get; set; } = 1;
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DeviceInfo Device { get; set; } = new();
    public string RequestedAction { get; set; } = string.Empty;
    public string? UndoOf { get; set; }
    public List<OperationEntry> Entries { get; set; } = [];
}

public sealed record StoredOperation(string Path, OperationLog Log);

public sealed record ConfirmationRequest(
    string Title,
    string Message,
    string? RequiredPhrase = null,
    bool IsDanger = false);
