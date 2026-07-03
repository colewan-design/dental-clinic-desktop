using DentalClinic.App.Services;
using DentalClinic.Shared;

namespace DentalClinic.App.Views;

public partial class PaymentMethodEditPage : ContentPage
{
    private readonly ApiClient _api;
    private readonly PaymentMethodDto? _existing;

    public event EventHandler? Saved;

    public PaymentMethodEditPage(ApiClient api, PaymentMethodDto? existing)
    {
        InitializeComponent();
        _api = api;
        _existing = existing;

        HeaderLabel.Text = existing is null ? "New payment method" : "Edit payment method";
        if (existing is not null)
        {
            NameEntry.Text = existing.Name;
            ActiveRow.IsVisible = true;
            ActiveSwitch.IsToggled = existing.IsActive;
        }
    }

    private async void OnSaveClicked(object? sender, EventArgs e)
    {
        ErrorLabel.IsVisible = false;
        if (string.IsNullOrWhiteSpace(NameEntry.Text))
        {
            ShowError("Name is required.");
            return;
        }

        var dto = new PaymentMethodDto
        {
            Id = _existing?.Id ?? 0,
            Name = NameEntry.Text.Trim(),
            IsActive = _existing is null || ActiveSwitch.IsToggled
        };

        try
        {
            await _api.SavePaymentMethodAsync(dto);
            Saved?.Invoke(this, EventArgs.Empty);
            await Navigation.PopModalAsync();
        }
        catch (ApiException ex)
        {
            ShowError(ex.Message);
        }
    }

    private void ShowError(string message)
    {
        ErrorLabel.Text = message;
        ErrorLabel.IsVisible = true;
    }

    private async void OnCancelClicked(object? sender, EventArgs e) => await Navigation.PopModalAsync();
}
