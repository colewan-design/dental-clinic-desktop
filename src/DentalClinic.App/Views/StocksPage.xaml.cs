using DentalClinic.App.Services;
using DentalClinic.Shared;

namespace DentalClinic.App.Views;

/// <summary>Display wrapper for one stock item row.</summary>
public record StockRowItem(StockItemDto Dto, bool CanEdit, bool CanAdjust)
{
    public string QuantityText => $"{Dto.QuantityOnHand} {Dto.Unit}";
    public string ReorderText => $"reorder at {Dto.ReorderThreshold}";
    public Color QuantityColor => Dto.IsLowStock ? Color.FromArgb("#F04438") : Color.FromArgb("#1B2437");
    public Color RowBackground => Dto.IsLowStock ? Color.FromArgb("#FEF4E6") : Colors.White;
}

public partial class StocksPage : ContentPage
{
    private readonly ApiClient _api;

    public StocksPage(ApiClient api)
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
            var items = await _api.GetStockItemsAsync();
            bool canEdit = _api.Session.Role == UserRole.Admin;
            bool canAdjust = _api.Session.CanAdjustStock;
            List.ItemsSource = items.Select(i => new StockRowItem(i, canEdit, canAdjust)).ToList();
        }
        catch (ApiException ex)
        {
            await DisplayAlert("Error", ex.Message, "OK");
        }
    }

    private async void OnAddClicked(object? sender, TappedEventArgs e)
    {
        var page = new StockEditPage(_api, null);
        page.Saved += async (_, _) => await LoadAsync();
        await Navigation.PushModalAsync(page);
    }

    private async void OnEditClicked(object? sender, EventArgs e)
    {
        if ((sender as Button)?.CommandParameter is not StockRowItem item) return;
        var page = new StockEditPage(_api, item.Dto);
        page.Saved += async (_, _) => await LoadAsync();
        await Navigation.PushModalAsync(page);
    }

    private async void OnAdjustClicked(object? sender, EventArgs e)
    {
        if ((sender as Button)?.CommandParameter is not StockRowItem item) return;
        var page = new StockAdjustPage(_api, item.Dto);
        page.Saved += async (_, _) => await LoadAsync();
        await Navigation.PushModalAsync(page);
    }
}
