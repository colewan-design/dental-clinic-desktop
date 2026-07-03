using DentalClinic.App.Services;
using DentalClinic.Shared;

namespace DentalClinic.App.Views;

/// <summary>Display wrapper for one purchase row.</summary>
public record PurchaseRowItem(PurchaseDto Dto, bool CanDelete)
{
    public string DateText => Dto.PurchaseDate.ToString("MMM d, yyyy");
    public string AmountText => $"₱{Dto.Amount:N2}";
}

public partial class PurchasesPage : ContentPage
{
    private readonly ApiClient _api;

    public PurchasesPage(ApiClient api)
    {
        InitializeComponent();
        _api = api;
        AddButton.IsVisible = _api.Session.Role == UserRole.Admin;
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
            var purchases = await _api.GetPurchasesAsync();
            bool canDelete = _api.Session.Role == UserRole.Admin;
            List.ItemsSource = purchases.Select(p => new PurchaseRowItem(p, canDelete)).ToList();
        }
        catch (ApiException ex)
        {
            await DisplayAlert("Error", ex.Message, "OK");
        }
    }

    private async void OnAddClicked(object? sender, TappedEventArgs e)
    {
        var page = new PurchaseEditPage(_api);
        page.Saved += async (_, _) => await LoadAsync();
        await Navigation.PushModalAsync(page);
    }

    private async void OnDeleteClicked(object? sender, EventArgs e)
    {
        if ((sender as Button)?.CommandParameter is not PurchaseRowItem item) return;
        bool confirm = await DisplayAlert("Delete purchase",
            $"Delete the purchase from {item.Dto.VendorName}?", "Delete", "Cancel");
        if (!confirm) return;

        try
        {
            await _api.DeletePurchaseAsync(item.Dto.Id);
            await LoadAsync();
        }
        catch (ApiException ex)
        {
            await DisplayAlert("Error", ex.Message, "OK");
        }
    }
}
