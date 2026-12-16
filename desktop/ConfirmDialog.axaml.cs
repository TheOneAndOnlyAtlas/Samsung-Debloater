using Avalonia.Controls;
using Avalonia.Interactivity;
using UniversalSamsungDebloater.Models;

namespace UniversalSamsungDebloater;

public partial class ConfirmDialog : Window
{
    private readonly string? _requiredPhrase;

    public ConfirmDialog()
    {
        InitializeComponent();
    }

    public ConfirmDialog(ConfirmationRequest request) : this()
    {
        Title = request.Title;
        TitleText.Text = request.Title;
        MessageText.Text = request.Message;
        _requiredPhrase = request.RequiredPhrase;
        if (request.IsDanger)
        {
            ContinueButton.Classes.Remove("primary");
            ContinueButton.Classes.Add("danger");
        }
        if (!string.IsNullOrWhiteSpace(_requiredPhrase))
        {
            PhrasePanel.IsVisible = true;
            PhrasePrompt.Text = $"Type {_requiredPhrase} to continue:";
            ContinueButton.IsEnabled = false;
        }
    }

    private void PhraseBox_TextChanged(object? sender, TextChangedEventArgs e) =>
        ContinueButton.IsEnabled = string.Equals(PhraseBox.Text?.Trim(), _requiredPhrase, StringComparison.Ordinal);

    private void Continue_Click(object? sender, RoutedEventArgs e) => Close(true);
    private void Cancel_Click(object? sender, RoutedEventArgs e) => Close(false);
}
