using DentalClinic.App.Services;
using DentalClinic.Shared;

namespace DentalClinic.App.Views;

/// <summary>Display wrapper for one ledger timeline entry.</summary>
public record LedgerRowItem(LedgerEntryDto Dto)
{
    public string DateText => Dto.Date.ToString("MMM d, yyyy");
    public bool IsDebit => Dto.Debit > 0;
    public string AmountText => IsDebit ? $"+₱{Dto.Debit:N2}" : $"-₱{Dto.Credit:N2}";
    public string RunningBalanceText => $"₱{Dto.RunningBalance:N2}";
    public Color MarkerColor => IsDebit ? Color.FromArgb("#F04438") : Color.FromArgb("#12B76A");
}

public partial class AccountLedgerPage : ContentPage
{
    private readonly ApiClient _api;
    private readonly PatientAccountDto _account;

    public AccountLedgerPage(ApiClient api, PatientAccountDto account)
    {
        InitializeComponent();
        _api = api;
        _account = account;
        HeaderLabel.Text = account.PatientName;
        BalanceLabel.Text = $"₱{account.Balance:N2}";
        BalanceLabel.TextColor = account.Balance > 0 ? Color.FromArgb("#F04438") : Color.FromArgb("#12B76A");
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        try
        {
            var ledger = await _api.GetLedgerAsync(_account.PatientId);
            List.ItemsSource = ledger.Select(l => new LedgerRowItem(l)).ToList();
        }
        catch (ApiException ex)
        {
            await DisplayAlert("Error", ex.Message, "OK");
        }
    }

    private async void OnCloseClicked(object? sender, EventArgs e) => await Navigation.PopModalAsync();
}
