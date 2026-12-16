using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Text;
using UniversalSamsungDebloater.Models;
using UniversalSamsungDebloater.Services;

namespace UniversalSamsungDebloater.ViewModels;

public sealed class MainWindowViewModel : ObservableObject
{
    private const string SelectedOnly = "Selected only";
    private const string CarrierReview = "Carrier review";
    private const string DisableChoice = "Disable (recommended)";
    private readonly CatalogService _catalogService = new();
    private readonly AdbService _adbService = new(new ProcessRunner());
    private readonly OperationStorage _storage = new();
    private readonly CatalogDocument _catalog;
    private readonly List<PackageItemViewModel> _packages;
    private PackageInventory? _inventory;
    private DeviceInfo? _deviceInfo;
    private string _adbPath = string.Empty;
    private AdbDevice? _selectedDevice;
    private PackageItemViewModel? _selectedPackage;
    private ObservableCollection<PackageItemViewModel> _visiblePackages = [];
    private string _searchText = string.Empty;
    private string _selectedCategory = "All categories";
    private string _selectedState = "All states";
    private string _selectedProfile = ProfilePolicy.SimpleDebloat;
    private string _selectedAction = DisableChoice;
    private bool _loadingProfile;
    private bool _showAbsent;
    private bool _riskAcknowledged;
    private bool _isBusy;
    private bool _isIndeterminate;
    private double _progressMaximum = 1;
    private double _progressValue;
    private string _statusText = "Connect your Galaxy, then refresh devices and scan to load a profile.";
    private string _statusKind = "Info";
    private string _deviceSummary = "Enable USB debugging on your Galaxy before connecting.";
    private string _activityText = string.Empty;

    public MainWindowViewModel()
    {
        _catalog = _catalogService.Load();
        _packages = _catalog.Packages.Select(item => new PackageItemViewModel(item)).ToList();
        foreach (var package in _packages) package.PropertyChanged += PackagePropertyChanged;

        _adbPath = AdbService.FindAdbPath() ?? string.Empty;
        Categories = new ObservableCollection<string>(new[] { "All categories" }.Concat(_packages.Select(item => item.Category).Distinct().OrderBy(value => value)));
        States = new ObservableCollection<string>(["All states", SelectedOnly, CarrierReview, PackageStates.Enabled, PackageStates.Disabled, PackageStates.Uninstalled, PackageStates.Absent, PackageStates.NotScanned]);
        Profiles = new ObservableCollection<string>(ProfilePolicy.Profiles);
        Actions = new ObservableCollection<string>([DisableChoice, "Uninstall for user 0"]);

        RefreshDevicesCommand = new AsyncCommand(RefreshDevicesAsync, () => !IsBusy);
        ScanDeviceCommand = new AsyncCommand(ScanDeviceAsync, () => !IsBusy && SelectedDevice is not null);
        LoadProfileCommand = new RelayCommand(LoadProfile, () => !IsBusy && _inventory is not null);
        SelectVisibleCommand = new RelayCommand(SelectVisible, () => !IsBusy && _inventory is not null);
        ClearSelectionCommand = new RelayCommand(ClearSelection, () => !IsBusy && SelectedCount > 0);
        ApplySelectionCommand = new AsyncCommand(ApplySelectionAsync, () => !IsBusy && _packages.Any(item => item.IsSelected && CanApply(item, CurrentAction)));
        RestoreSelectionCommand = new AsyncCommand(RestoreSelectionAsync, () => !IsBusy && _packages.Any(item => item.IsSelected && item.CanRestore));
        UndoCommand = new AsyncCommand(UndoAsync, () => !IsBusy && _deviceInfo is not null);

        ApplyFilters();
        AppendActivity($"Loaded {_catalog.PackageCount:N0} curated package definitions.");
    }

    public Func<ConfirmationRequest, Task<bool>>? ConfirmAsync { get; set; }

    public ObservableCollection<AdbDevice> Devices { get; } = [];
    public ObservableCollection<string> Categories { get; }
    public ObservableCollection<string> States { get; }
    public ObservableCollection<string> Profiles { get; }
    public ObservableCollection<string> Actions { get; }

    public AsyncCommand RefreshDevicesCommand { get; }
    public AsyncCommand ScanDeviceCommand { get; }
    public RelayCommand LoadProfileCommand { get; }
    public RelayCommand SelectVisibleCommand { get; }
    public RelayCommand ClearSelectionCommand { get; }
    public AsyncCommand ApplySelectionCommand { get; }
    public AsyncCommand RestoreSelectionCommand { get; }
    public AsyncCommand UndoCommand { get; }

    public string AdbPath
    {
        get => _adbPath;
        set { if (SetProperty(ref _adbPath, value)) ResetScan(); }
    }
    public AdbDevice? SelectedDevice
    {
        get => _selectedDevice;
        set
        {
            if (SetProperty(ref _selectedDevice, value)) ResetScan();
        }
    }
    public PackageItemViewModel? SelectedPackage
    {
        get => _selectedPackage;
        set
        {
            if (SetProperty(ref _selectedPackage, value)) OnPropertyChanged(nameof(HasSelectedPackage));
        }
    }
    public bool HasSelectedPackage => SelectedPackage is not null;
    public ObservableCollection<PackageItemViewModel> VisiblePackages
    {
        get => _visiblePackages;
        private set
        {
            if (SetProperty(ref _visiblePackages, value)) OnPropertyChanged(nameof(IsPackageListEmpty));
        }
    }
    public bool IsPackageListEmpty => VisiblePackages.Count == 0;
    public string SearchText
    {
        get => _searchText;
        set { if (SetProperty(ref _searchText, value)) ApplyFilters(); }
    }
    public string SelectedCategory
    {
        get => _selectedCategory;
        set { if (SetProperty(ref _selectedCategory, value)) ApplyFilters(); }
    }
    public string SelectedState
    {
        get => _selectedState;
        set { if (SetProperty(ref _selectedState, value)) ApplyFilters(); }
    }
    public string SelectedProfile
    {
        get => _selectedProfile;
        set
        {
            if (SetProperty(ref _selectedProfile, value)) OnPropertyChanged(nameof(ProfileDescription));
        }
    }
    public string ProfileDescription => ProfilePolicy.GetDescription(SelectedProfile);
    public string SelectedAction
    {
        get => _selectedAction;
        set
        {
            if (!SetProperty(ref _selectedAction, value)) return;
            OnPropertyChanged(nameof(HasHighRiskSelection));
            OnPropertyChanged(nameof(ActionHint));
            RaiseCommandStates();
        }
    }
    private string CurrentAction => SelectedAction.StartsWith("Uninstall", StringComparison.Ordinal)
        ? PackageActions.Uninstall : PackageActions.Disable;
    public string ActionHint => CurrentAction == PackageActions.Disable
        ? "Keeps app data and can be reversed with Restore."
        : "Available for eligible system preloads. App data may be removed.";
    public bool ShowAbsent
    {
        get => _showAbsent;
        set { if (SetProperty(ref _showAbsent, value)) ApplyFilters(); }
    }
    public bool RiskAcknowledged { get => _riskAcknowledged; set => SetProperty(ref _riskAcknowledged, value); }
    public bool IsBusy
    {
        get => _isBusy;
        private set
        {
            if (SetProperty(ref _isBusy, value))
            {
                OnPropertyChanged(nameof(IsNotBusy));
                RaiseCommandStates();
            }
        }
    }
    public bool IsNotBusy => !IsBusy;
    public string ReleaseLabel => $"v{AppRelease.Version}";
    public bool NeedsDeviceScan => _inventory is null;
    public string ConnectionLabel => _inventory is not null ? "Galaxy scanned" : SelectedDevice?.State switch
    {
        "device" => "Ready to scan",
        "unauthorized" => "USB authorization needed",
        "offline" => "Device offline",
        _ => string.IsNullOrWhiteSpace(AdbPath) ? "ADB required" : "No device selected"
    };
    public string ConnectionKind => _inventory is not null ? "Success" :
        SelectedDevice?.State is "unauthorized" or "offline" ? "Warning" : "Info";
    public bool IsIndeterminate { get => _isIndeterminate; private set => SetProperty(ref _isIndeterminate, value); }
    public double ProgressMaximum { get => _progressMaximum; private set => SetProperty(ref _progressMaximum, value); }
    public double ProgressValue { get => _progressValue; private set => SetProperty(ref _progressValue, value); }
    public string StatusText { get => _statusText; private set => SetProperty(ref _statusText, value); }
    public string StatusKind { get => _statusKind; private set => SetProperty(ref _statusKind, value); }
    public string DeviceSummary { get => _deviceSummary; private set => SetProperty(ref _deviceSummary, value); }
    public string ActivityText { get => _activityText; private set => SetProperty(ref _activityText, value); }
    public int SelectedCount => _packages.Count(item => item.IsSelected);
    public bool HasHighRiskSelection => _packages.Any(item => item.IsSelected && item.RiskRank >= 2 && CanApply(item, CurrentAction));
    public int VisibleCount => VisiblePackages.Count;
    public int MatchedCount => _packages.Count(item => item.IsOnDevice);
    public int CatalogCount => _catalog.PackageCount;
    public bool CanExportSelection => !IsBusy && _packages.Any(item => item.IsSelected && CanApply(item, CurrentAction));
    public string DataDirectory => _storage.RootDirectory;

    public async Task RefreshDevicesAsync()
    {
        await RunBusyAsync("Starting ADB and looking for devices…", async () =>
        {
            var devices = await _adbService.GetDevicesAsync(AdbPath);
            Devices.Clear();
            foreach (var device in devices) Devices.Add(device);
            SelectedDevice = Devices.FirstOrDefault(item => item.State == "device") ?? Devices.FirstOrDefault();
            var ready = Devices.Count(item => item.State == "device");
            SetStatus(devices.Count == 0
                    ? "No device found. Unlock the phone, enable USB debugging, and accept the authorization prompt."
                    : $"Found {devices.Count} device(s); {ready} ready. Select one and scan.",
                devices.Count == 0 ? "Warning" : "Success");
            AppendActivity($"Device refresh found {devices.Count} device(s); {ready} ready.");
        });
    }

    public async Task ScanDeviceAsync()
    {
        if (SelectedDevice is null) return;
        if (SelectedDevice.State != "device")
        {
            SetStatus($"The selected device is {SelectedDevice.State}. Unlock it and authorize USB debugging.", "Warning");
            return;
        }

        await RunBusyAsync("Reading Samsung device information and package states…", async () =>
        {
            var serial = SelectedDevice.Serial;
            ResetScan();
            var info = await _adbService.GetDeviceInfoAsync(AdbPath, serial);
            if (!info.IsSamsung)
                throw new InvalidOperationException($"This tool only operates on Samsung devices. Detected manufacturer: {info.Manufacturer}");
            _inventory = await _adbService.GetPackageInventoryAsync(AdbPath, serial);
            _deviceInfo = info;
            NotifyConnection();
            UpdatePackageStates();
            DeviceSummary = $"{_deviceInfo.Model}  •  One UI {_deviceInfo.OneUiVersion}  •  Android {_deviceInfo.AndroidVersion} (API {_deviceInfo.ApiLevel})  •  CSC {_deviceInfo.SalesCode}  •  patch {_deviceInfo.SecurityPatch}";
            SetStatus($"Scan complete. {MatchedCount:N0} relevant catalog packages found.", "Success");
            AppendActivity($"Scanned {_deviceInfo.Model}: {MatchedCount:N0} catalog matches.");
        });
    }

    public void LoadProfile()
    {
        if (_inventory is null) return;
        _loadingProfile = true;
        foreach (var item in _packages)
        {
            item.IsSelected = item.CanDisable && ProfilePolicy.Matches(SelectedProfile, item.Catalog, item.IsSystem);
        }
        _loadingProfile = false;

        var count = SelectedCount;
        var switchToDisable = CurrentAction == PackageActions.Uninstall && _packages.Any(item => item.IsSelected && !item.CanUninstall);
        if (switchToDisable) SelectedAction = DisableChoice;
        RiskAcknowledged = false;
        SearchText = string.Empty;
        SelectedCategory = "All categories";
        SelectedState = SelectedProfile == ProfilePolicy.CarrierDebloat ? CarrierReview : count > 0 ? SelectedOnly : "All states";
        ApplyFilters();
        AppendActivity($"Loaded profile “{SelectedProfile}” with {count:N0} package(s).");
        var status = count == 0 ? "This profile has no enabled matches on your device." :
            $"{count:N0} app(s) selected. Uncheck anything you use before applying.";
        if (switchToDisable) status += " Switched to Disable to include apps without a system copy.";
        if (SelectedProfile == ProfilePolicy.CarrierDebloat)
        {
            var protectedCount = _packages.Count(item => item.IsOnDevice && item.IsProtected && ProfilePolicy.IsCarrierCandidate(item.Package));
            if (protectedCount > 0) status += $" Kept {protectedCount:N0} protected carrier package(s) on this device.";
        }
        SetStatus(status, count == 0 || ProfilePolicy.IsExpert(SelectedProfile) ? "Warning" : "Info");
    }

    public void SelectVisible()
    {
        foreach (var item in VisiblePackages.Where(item => CanApply(item, PackageActions.Disable) &&
                                                          ProfilePolicy.Matches(ProfilePolicy.SimpleDebloat, item.Catalog, item.IsSystem)))
            item.IsSelected = true;
        NotifyCounts();
    }

    public void ClearSelection()
    {
        foreach (var item in _packages) item.IsSelected = false;
        if (SelectedState == SelectedOnly) SelectedState = "All states";
        else NotifyCounts();
    }

    public Task ApplySelectionAsync() => PerformOperationAsync(CurrentAction);

    public Task RestoreSelectionAsync() => PerformOperationAsync(PackageActions.Restore);

    public async Task ExportSelectionAsync(string path)
    {
        var action = CurrentAction;
        var packages = _packages.Where(item => item.IsSelected && CanApply(item, action)).Select(item => item.Package).ToList();
        if (packages.Count == 0) throw new InvalidOperationException("Select at least one app eligible for the chosen action.");
        var powerShell = Path.GetExtension(path).Equals(".ps1", StringComparison.OrdinalIgnoreCase);
        var lines = new List<string>();
        if (powerShell)
        {
            lines.Add("# Generated by Universal Samsung Debloater - By: Atlas (dxpectra)");
            lines.Add("$ErrorActionPreference = 'Continue'");
            foreach (var package in packages)
            {
                lines.Add(action == PackageActions.Uninstall
                    ? $"& adb shell pm uninstall --user 0 {package}"
                    : $"& adb shell pm disable-user --user 0 {package}");
            }
        }
        else
        {
            lines.Add("#!/usr/bin/env sh");
            lines.Add("# Generated by Universal Samsung Debloater - By: Atlas (dxpectra)");
            lines.Add("set -u");
            foreach (var package in packages)
            {
                lines.Add(action == PackageActions.Uninstall
                    ? $"adb shell pm uninstall --user 0 {package}"
                    : $"adb shell pm disable-user --user 0 {package}");
            }
        }
        await File.WriteAllLinesAsync(path, lines, new UTF8Encoding(false));
        if (!OperatingSystem.IsWindows() && !powerShell)
        {
            try
            {
                File.SetUnixFileMode(path, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute |
                                           UnixFileMode.GroupRead | UnixFileMode.GroupExecute |
                                           UnixFileMode.OtherRead | UnixFileMode.OtherExecute);
            }
            catch { }
        }
        AppendActivity($"Exported {packages.Count:N0} commands to {path}.");
        SetStatus("Selection exported successfully.", "Success");
    }

    public async Task UndoAsync()
    {
        if (_deviceInfo is null || _inventory is null) return;
        var stored = await _storage.GetLatestUndoableAsync(_deviceInfo.Serial);
        if (stored is null)
        {
            SetStatus("No unapplied operation log was found for this device.", "Warning");
            return;
        }
        var successful = stored.Log.Entries.Where(entry => entry.Success).ToList();
        if (successful.Count == 0)
        {
            SetStatus("The latest operation contains no successful changes to undo.", "Warning");
            return;
        }
        if (!await Confirm(new ConfirmationRequest(
                "Undo last operation",
                $"Restore the previous package states from the latest {stored.Log.RequestedAction} operation ({successful.Count:N0} changes)?"))) return;

        await RunBusyAsync("Undoing the latest logged operation…", async () =>
        {
            BeginProgress(successful.Count);
            var undoEntries = new List<OperationEntry>();
            var successCount = 0;
            foreach (var entry in successful)
            {
                var currentState = _inventory.GetState(entry.Package);
                var inverse = new List<string>();
                if (entry.Action is PackageActions.Disable or PackageActions.Uninstall)
                {
                    if (entry.PreviousState == PackageStates.Enabled) inverse.Add(PackageActions.Restore);
                    else if (entry.PreviousState == PackageStates.Disabled) inverse.AddRange([PackageActions.Restore, PackageActions.Disable]);
                }
                else if (entry.Action == PackageActions.Restore)
                {
                    if (entry.PreviousState == PackageStates.Uninstalled) inverse.Add(PackageActions.Uninstall);
                    else if (entry.PreviousState == PackageStates.Disabled) inverse.Add(PackageActions.Disable);
                }

                var ok = true;
                var outputs = new List<string>();
                foreach (var action in inverse)
                {
                    if (action != PackageActions.Restore && !_packages.Any(item => item.Package == entry.Package &&
                        (action == PackageActions.Uninstall ? ProfilePolicy.CanUninstall(item.Catalog, item.IsSystem) :
                            ProfilePolicy.CanDisable(item.Catalog, item.IsSystem))))
                    {
                        ok = false;
                        outputs.Add("Skipped a destructive action blocked by the current package policy.");
                        continue;
                    }
                    var result = await _adbService.ApplyPackageActionAsync(AdbPath, _deviceInfo.Serial, entry.Package, action, currentState: currentState);
                    ok &= result.Success;
                    outputs.Add(result.Output);
                }
                if (ok) successCount++;
                undoEntries.Add(new OperationEntry
                {
                    Package = entry.Package,
                    Name = entry.Name,
                    PreviousState = currentState,
                    Action = "Undo",
                    Success = ok,
                    Output = inverse.Count == 0 ? "No inverse action was necessary." : string.Join(" | ", outputs)
                });
                AppendActivity($"Undo {entry.Package}: {(ok ? "OK" : "FAILED")}");
                ProgressValue++;
            }
            await _storage.SaveOperationAsync(_deviceInfo, "Undo", undoEntries, Path.GetFileName(stored.Path));
            _inventory = await _adbService.GetPackageInventoryAsync(AdbPath, _deviceInfo.Serial);
            UpdatePackageStates();
            SetStatus($"Undo complete: {successCount:N0} of {successful.Count:N0} package states restored.", successCount == successful.Count ? "Success" : "Warning");
        });
    }

    private async Task PerformOperationAsync(string action)
    {
        if (_deviceInfo is null || _inventory is null) return;
        var selected = _packages.Where(item => item.IsSelected).ToList();
        var actionable = selected.Where(item =>
            action == PackageActions.Restore
                ? item.CanRestore
                : CanApply(item, action)).ToList();
        if (actionable.Count == 0)
        {
            SetStatus($"No selected package is actionable for {action}.", "Warning");
            return;
        }

        if (action != PackageActions.Restore)
        {
            var high = actionable.Count(item => item.RiskRank >= 2);
            var critical = actionable.Count(item => ProfilePolicy.RequiresTypedConfirmation(item.Catalog));
            if (high > 0 && !RiskAcknowledged)
            {
                SetStatus($"The selection contains {high:N0} High/Critical package(s). Review them and acknowledge the risk first.", "Warning");
                return;
            }
            if (critical > 0 && !await Confirm(new ConfirmationRequest(
                    "Confirm expert changes",
                    $"You selected {critical:N0} package(s) with system-wide effects. Depending on the selection, Play services, notifications, payments, captions, translation, or AI features may stop working.",
                    "I UNDERSTAND",
                    true))) return;
        }

        var verb = action switch { PackageActions.Disable => "disable", PackageActions.Uninstall => "uninstall for user 0", _ => "restore" };
        if (!await Confirm(new ConfirmationRequest(
                "Confirm package operation",
                $"Ready to {verb} {actionable.Count:N0} package(s) on {_deviceInfo.Model}. A package-state snapshot will be saved first."
                + (action == PackageActions.Uninstall ? " Uninstalling may remove app data. Use Disable to keep it." : "")
                + (selected.Count > actionable.Count ? $" {selected.Count - actionable.Count:N0} selected item(s) are ineligible for this action and will be skipped." : ""),
                null,
                action != PackageActions.Restore))) return;

        await RunBusyAsync($"{action} in progress…", async () =>
        {
            BeginProgress(actionable.Count);
            var snapshot = await _storage.SaveSnapshotAsync(_deviceInfo, _inventory, _catalog);
            AppendActivity($"Saved snapshot: {Path.GetFileName(snapshot)}");
            var entries = new List<OperationEntry>();
            var successCount = 0;
            foreach (var item in actionable)
            {
                var previousState = item.State;
                PackageActionResult result;
                try
                {
                    result = await _adbService.ApplyPackageActionAsync(AdbPath, _deviceInfo.Serial, item.Package, action, currentState: previousState);
                }
                catch (Exception exception)
                {
                    result = new PackageActionResult { Package = item.Package, Action = action, Success = false, Output = exception.Message };
                }
                if (result.Success) successCount++;
                entries.Add(new OperationEntry
                {
                    Package = item.Package,
                    Name = item.Name,
                    PreviousState = previousState,
                    Action = action,
                    Success = result.Success,
                    Output = result.Output
                });
                AppendActivity($"{action} {item.Package}: {(result.Success ? "OK" : "FAILED")}");
                ProgressValue++;
            }
            var operation = await _storage.SaveOperationAsync(_deviceInfo, action, entries);
            AppendActivity($"Saved operation log: {Path.GetFileName(operation)}");
            _inventory = await _adbService.GetPackageInventoryAsync(AdbPath, _deviceInfo.Serial);
            UpdatePackageStates();
            ClearSelection();
            SetStatus($"{action} complete: {successCount:N0} of {actionable.Count:N0} succeeded. Reboot and test the features you use.", successCount == actionable.Count ? "Success" : "Warning");
        });
    }

    private async Task<bool> Confirm(ConfirmationRequest request) =>
        ConfirmAsync is not null && await ConfirmAsync(request);

    private async Task RunBusyAsync(string initialStatus, Func<Task> action)
    {
        if (IsBusy) return;
        IsBusy = true;
        IsIndeterminate = true;
        SetStatus(initialStatus, "Info");
        try { await action(); }
        catch (Exception exception)
        {
            AppendActivity($"ERROR: {exception.Message}");
            SetStatus(exception.Message, "Error");
        }
        finally
        {
            IsBusy = false;
            IsIndeterminate = false;
            ProgressValue = 0;
        }
    }

    private void BeginProgress(int maximum)
    {
        IsIndeterminate = false;
        ProgressMaximum = Math.Max(1, maximum);
        ProgressValue = 0;
    }

    private void UpdatePackageStates()
    {
        if (_inventory is null) return;
        foreach (var item in _packages)
        {
            item.IsSystem = _inventory.System.Contains(item.Package);
            item.State = _inventory.GetState(item.Package);
        }
        ApplyFilters();
        NotifyCounts();
    }

    private static bool CanApply(PackageItemViewModel item, string action) =>
        action == PackageActions.Uninstall ? item.CanUninstall : item.CanDisable;

    private void ResetScan()
    {
        _inventory = null;
        _deviceInfo = null;
        RiskAcknowledged = false;
        if (SelectedState == SelectedOnly) SelectedState = "All states";
        DeviceSummary = SelectedDevice is null ? "Enable USB debugging on your Galaxy before connecting."
            : "Scan this Galaxy to read its package states.";
        foreach (var item in _packages)
        {
            item.State = PackageStates.NotScanned;
            item.IsSystem = false;
        }
        ApplyFilters();
        NotifyConnection();
    }

    private void NotifyConnection()
    {
        OnPropertyChanged(nameof(ConnectionLabel));
        OnPropertyChanged(nameof(ConnectionKind));
        OnPropertyChanged(nameof(NeedsDeviceScan));
    }

    private void ApplyFilters()
    {
        IEnumerable<PackageItemViewModel> query = _packages;
        if (!ShowAbsent) query = query.Where(item => item.State != PackageStates.Absent);
        if (SelectedCategory != "All categories") query = query.Where(item => item.Category == SelectedCategory);
        if (SelectedState == SelectedOnly) query = query.Where(item => item.IsSelected);
        else if (SelectedState == CarrierReview) query = query.Where(item => ProfilePolicy.IsCarrierCandidate(item.Package));
        else if (SelectedState != "All states") query = query.Where(item => item.State == SelectedState);
        if (!string.IsNullOrWhiteSpace(SearchText))
        {
            var search = SearchText.Trim();
            query = query.Where(item =>
                item.Package.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                item.Name.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                item.Description.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                item.TagsText.Contains(search, StringComparison.OrdinalIgnoreCase));
        }
        VisiblePackages = new ObservableCollection<PackageItemViewModel>(SelectedState == SelectedOnly
            ? query.OrderBy(item => item.Name)
            : query.OrderBy(item => item.Category).ThenBy(item => item.Package));
        NotifyCounts();
    }

    private void PackagePropertyChanged(object? sender, PropertyChangedEventArgs args)
    {
        if (args.PropertyName != nameof(PackageItemViewModel.IsSelected) || _loadingProfile) return;
        if (SelectedState == SelectedOnly) ApplyFilters();
        else NotifyCounts();
    }

    private void NotifyCounts()
    {
        OnPropertyChanged(nameof(SelectedCount));
        OnPropertyChanged(nameof(VisibleCount));
        OnPropertyChanged(nameof(MatchedCount));
        OnPropertyChanged(nameof(HasHighRiskSelection));
        RaiseCommandStates();
    }

    private void RaiseCommandStates()
    {
        OnPropertyChanged(nameof(CanExportSelection));
        RefreshDevicesCommand.RaiseCanExecuteChanged();
        ScanDeviceCommand.RaiseCanExecuteChanged();
        LoadProfileCommand.RaiseCanExecuteChanged();
        SelectVisibleCommand.RaiseCanExecuteChanged();
        ClearSelectionCommand.RaiseCanExecuteChanged();
        ApplySelectionCommand.RaiseCanExecuteChanged();
        RestoreSelectionCommand.RaiseCanExecuteChanged();
        UndoCommand.RaiseCanExecuteChanged();
    }

    private void SetStatus(string text, string kind)
    {
        StatusText = text;
        StatusKind = kind;
    }

    private void AppendActivity(string message)
    {
        var line = $"[{DateTime.Now:HH:mm:ss}] {message}";
        ActivityText = string.IsNullOrEmpty(ActivityText) ? line : ActivityText + Environment.NewLine + line;
        if (ActivityText.Length > 24_000) ActivityText = ActivityText[^20_000..];
    }
}
