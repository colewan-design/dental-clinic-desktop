using DentalClinic.App.Services;
using DentalClinic.Shared;

namespace DentalClinic.App.Views;

/// <summary>Display wrapper for one patient account row.</summary>
public record AccountRowItem(PatientAccountDto Dto)
{
    public string InvoiceCountText => $"{Dto.InvoiceCount} invoice(s)";
    public string BilledText => $"Billed ₱{Dto.TotalBilled:N2}";
    public string BalanceText => $"₱{Dto.Balance:N2}";
    public Color BalanceColor => Dto.Balance > 0 ? Color.FromArgb("#F04438") : Color.FromArgb("#12B76A");
}

public partial class AccountsPage : ContentPage
{
    private readonly ApiClient _api;

    public AccountsPage(ApiClient api)
    {
        InitializeComponent();
        _api = api;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await LoadAsync();
    }

    private async Task LoadAsync()
    {
        try
        {
            var accounts = await _api.GetAccountsAsync();
            List.ItemsSource = accounts.Select(a => new AccountRowItem(a)).ToList();
            TotalOutstandingLabel.Text = $"₱{accounts.Sum(a => a.Balance):N2}";
        }
        catch (ApiException ex)
        {
            await DisplayAlert("Error", ex.Message, "OK");
        }
    }

    private async void OnRowTapped(object? sender, TappedEventArgs e)
    {
        if (e.Parameter is not AccountRowItem item) return;
        await Navigation.PushModalAsync(new AccountLedgerPage(_api, item.Dto));
    }
}
