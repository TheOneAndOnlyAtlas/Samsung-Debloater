using System.Text.Json.Serialization;

namespace UniversalSamsungDebloater.Models;

public sealed class CatalogDocument
{
    public int SchemaVersion { get; set; }
    public string GeneratedAt { get; set; } = string.Empty;
    public int PackageCount { get; set; }
    public List<CatalogSource> Sources { get; set; } = [];
    public List<CatalogPackage> Packages { get; set; } = [];
}

public sealed class CatalogSource
{
    public string Name { get; set; } = string.Empty;
    public string Url { get; set; } = string.Empty;
    public string License { get; set; } = string.Empty;
}

public sealed class CatalogPackage
{
    public string Package { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public string Risk { get; set; } = string.Empty;
    public bool Protected { get; set; }
    public List<string> Tags { get; set; } = [];
    public string Description { get; set; } = string.Empty;
    public List<string> Sources { get; set; } = [];
}
