using UniversalSamsungDebloater.Models;
using UniversalSamsungDebloater.Services;

namespace UniversalSamsungDebloater.ViewModels;

public sealed class PackageItemViewModel : ObservableObject
{
    private bool _isSelected;
    private string _state = PackageStates.NotScanned;
    private bool _isSystem;

    public PackageItemViewModel(CatalogPackage catalog) => Catalog = catalog;

    public CatalogPackage Catalog { get; }
    public string Package => Catalog.Package;
    public string Name => Catalog.Name;
    public string Category => Catalog.Category;
    public string Risk => ProfilePolicy.GetRisk(Catalog);
    public string RiskLabel => IsProtected ? "Protected" : Risk;
    public bool IsProtected => ProfilePolicy.IsCoreProtected(Catalog);
    public bool CanDisable => State == PackageStates.Enabled && ProfilePolicy.CanDisable(Catalog, IsSystem);
    public bool CanUninstall => State is PackageStates.Enabled or PackageStates.Disabled &&
                                ProfilePolicy.CanUninstall(Catalog, IsSystem);
    public bool CanRestore => State is PackageStates.Disabled or PackageStates.Uninstalled;
    public bool CanSelect => CanDisable || CanUninstall || CanRestore;
    public string ProtectionNote => CarrierProfile.GetKeepReason(Package) is { } reason ? $"Protected. {reason}" :
        IsProtected ? "Core protection. Restore is available if the package was changed." :
        !ProfilePolicy.CanChange(Catalog) || IsOnDevice && !ProfilePolicy.CanDisable(Catalog, IsSystem)
            ? "Reference entry. Only restore is available if the package was changed."
            : IsOnDevice && !IsSystem ? "Use Disable for this app. There is no system copy to reinstall." : string.Empty;
    public string TagsText => string.Join(", ", Catalog.Tags);
    public string SourcesText => string.Join(", ", Catalog.Sources);
    public string Description => CarrierProfile.GetFeatureImpact(Package) is { } impact ? $"{impact} {Catalog.Description}" : Catalog.Description;
    public int RiskRank => Risk switch { "Low" => 0, "Medium" => 1, "High" => 2, _ => 3 };

    public bool IsSelected
    {
        get => _isSelected;
        set
        {
            if (value && !CanSelect) return;
            SetProperty(ref _isSelected, value);
        }
    }

    public string State
    {
        get => _state;
        set
        {
            if (SetProperty(ref _state, value))
            {
                OnPropertyChanged(nameof(IsOnDevice));
                RefreshAvailability();
            }
        }
    }

    public bool IsSystem
    {
        get => _isSystem;
        set { if (SetProperty(ref _isSystem, value)) RefreshAvailability(); }
    }

    public bool IsOnDevice => State is PackageStates.Enabled or PackageStates.Disabled or PackageStates.Uninstalled;

    private void RefreshAvailability()
    {
        if (!CanSelect) IsSelected = false;
        OnPropertyChanged(nameof(CanSelect));
        OnPropertyChanged(nameof(ProtectionNote));
    }
}
