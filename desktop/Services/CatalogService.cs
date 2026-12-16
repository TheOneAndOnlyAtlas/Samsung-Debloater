using System.Text.Json;
using UniversalSamsungDebloater.Models;

namespace UniversalSamsungDebloater.Services;

public sealed class CatalogService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public string ResolveCatalogPath()
    {
        var candidates = new List<string>
        {
            Path.Combine(AppContext.BaseDirectory, "data", "packages.json")
        };

        if (OperatingSystem.IsMacOS())
        {
            candidates.Add(Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "Resources", "data", "packages.json")));
        }

        foreach (var candidate in candidates)
        {
            if (File.Exists(candidate)) return candidate;
        }

        throw new FileNotFoundException("The package catalog could not be found.", candidates[0]);
    }

    public CatalogDocument Load()
    {
        var path = ResolveCatalogPath();
        using var stream = File.OpenRead(path);
        var catalog = JsonSerializer.Deserialize<CatalogDocument>(stream, JsonOptions)
            ?? throw new InvalidDataException("The package catalog is empty or invalid.");
        Validate(catalog);
        return catalog;
    }

    public static void Validate(CatalogDocument catalog)
    {
        if (catalog.SchemaVersion < 1 || catalog.Packages.Count == 0)
            throw new InvalidDataException("The package catalog schema is invalid.");

        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var package in catalog.Packages)
        {
            if (!AdbService.IsValidPackageName(package.Package))
                throw new InvalidDataException($"Invalid package name in catalog: {package.Package}");
            if (!seen.Add(package.Package))
                throw new InvalidDataException($"Duplicate package in catalog: {package.Package}");
        }
    }
}
