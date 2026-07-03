using DentalClinic.App.Services;
using DentalClinic.Shared;

namespace DentalClinic.App.Views;

public partial class StockEditPage : ContentPage
{
    private readonly ApiClient _api;
    private readonly StockItemDto? _existing;

    public event EventHandler? Saved;

    public StockEditPage(ApiClient api, StockItemDto? existing)
    {
        InitializeComponent();
        _api = api;
        _existing = existing;

        HeaderLabel.Text = existing is null ? "New stock item" : "Edit stock item";

        if (existing is not null)
        {
            NameEntry.Text = existing.Name;
            SkuEntry.Text = existing.Sku;
            UnitEntry.Text = existing.Unit;
            ReorderEntry.Text = existing.ReorderThreshold.ToString();
            UnitCostEntry.Text = existing.UnitCost.ToString("0.##");
            SupplierEntry.Text = existing.Supplier;
            InitialQtyRow.IsVisible = false;
        }
    }

    private async void OnSaveClicked(object? sender, EventArgs e)
    {
        ErrorLabel.IsVisible = false;

        if (string.IsNullOrWhiteSpace(NameEntry.Text) || string.IsNullOrWhiteSpace(UnitEntry.Text))
        {
            ShowError("Name and unit are required.");
            return;
        }
        if (!int.TryParse(ReorderEntry.Text, out int reorder) || reorder < 0)
        {
            ShowError("Enter a valid reorder threshold.");
            return;
        }
        if (!decimal.TryParse(UnitCostEntry.Text, out decimal cost) || cost < 0)
        {
            ShowError("Enter a valid unit cost.");
            return;
        }

        try
        {
            if (_existing is null)
            {
                if (!int.TryParse(InitialQuantityEntry.Text, out int initialQty) || initialQty < 0)
                {
                    ShowError("Enter a valid initial quantity.");
                    return;
                }
                await _api.CreateStockItemAsync(new CreateStockItemRequest
                {
                    Name = NameEntry.Text.Trim(),
                    Sku = SkuEntry.Text?.Trim(),
                    Unit = UnitEntry.Text.Trim(),
                    ReorderThreshold = reorder,
                    UnitCost = cost,
                    Supplier = SupplierEntry.Text?.Trim(),
                    InitialQuantity = initialQty
                });
            }
            else
            {
                await _api.UpdateStockItemAsync(_existing.Id, new UpdateStockItemRequest
                {
                    Name = NameEntry.Text.Trim(),
                    Sku = SkuEntry.Text?.Trim(),
                    Unit = UnitEntry.Text.Trim(),
                    ReorderThreshold = reorder,
                    UnitCost = cost,
                    Supplier = SupplierEntry.Text?.Trim()
                });
            }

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
