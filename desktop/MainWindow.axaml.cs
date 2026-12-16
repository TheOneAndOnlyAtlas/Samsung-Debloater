using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using UniversalSamsungDebloater.Models;
using UniversalSamsungDebloater.Services;
using UniversalSamsungDebloater.ViewModels;

namespace UniversalSamsungDebloater;

public partial class MainWindow : Window
{
    private readonly MainWindowViewModel _viewModel;

    public MainWindow()
    {
        InitializeComponent();
        _viewModel = new MainWindowViewModel();
        _viewModel.ConfirmAsync = ConfirmAsync;
        DataContext = _viewModel;
        SizeChanged += (_, args) => DetailsPanel.Height = args.NewSize.Height < 760 ? 112 : 148;
    }

    private async void BrowseAdb_Click(object? sender, RoutedEventArgs e)
    {
        var files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = "Select adb from Android Platform-Tools",
            AllowMultiple = false,
            FileTypeFilter =
            [
                new FilePickerFileType("Android Debug Bridge")
                {
                    Patterns = OperatingSystem.IsWindows() ? ["adb.exe"] : ["adb", "*"]
                }
            ]
        });
        var file = files.FirstOrDefault();
        if (file?.Path.IsFile == true) _viewModel.AdbPath = file.Path.LocalPath;
    }

    private async void Export_Click(object? sender, RoutedEventArgs e)
    {
        var usePowerShell = OperatingSystem.IsWindows();
        var extension = usePowerShell ? "ps1" : "sh";
        var file = await StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title = "Export selected ADB commands",
            SuggestedFileName = $"universal-samsung-debloater-selection.{extension}",
            DefaultExtension = extension,
            FileTypeChoices =
            [
                new FilePickerFileType(usePowerShell ? "PowerShell script" : "Shell script")
                {
                    Patterns = usePowerShell ? ["*.ps1"] : ["*.sh"]
                }
            ]
        });
        if (file?.Path.IsFile != true) return;
        try
        {
            await _viewModel.ExportSelectionAsync(file.Path.LocalPath);
        }
        catch (Exception exception)
        {
            await ConfirmAsync(new ConfirmationRequest("Export failed", exception.Message));
        }
    }

    private void OpenLogs_Click(object? sender, RoutedEventArgs e) =>
        PlatformService.OpenDirectory(Path.Combine(_viewModel.DataDirectory, "logs"));

    private void Help_Click(object? sender, RoutedEventArgs e)
    {
        var directory = AppContext.BaseDirectory;
        if (OperatingSystem.IsMacOS() && !File.Exists(Path.Combine(directory, "README.md")))
            directory = Path.GetFullPath(Path.Combine(directory, "..", "Resources"));

        if (File.Exists(Path.Combine(directory, "README.md"))) PlatformService.OpenDirectory(directory);
    }

    private async Task<bool> ConfirmAsync(ConfirmationRequest request)
    {
        var dialog = new ConfirmDialog(request);
        return await dialog.ShowDialog<bool>(this);
    }
}
