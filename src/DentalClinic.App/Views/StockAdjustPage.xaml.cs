using DentalClinic.App.Services;
using DentalClinic.Shared;

namespace DentalClinic.App.Views;

public partial class StockAdjustPage : ContentPage
{
    private readonly ApiClient _api;
    private readonly StockItemDto _item;

    public event EventHandler? Saved;

    public StockAdjustPage(ApiClient api, StockItemDto item)
    {
        InitializeComponent();
        _api = api;
        _item = item;

        HeaderLabel.Text = $"Adjust: {item.Name}";
        CurrentQtyLabel.Text = $"Currently {item.QuantityOnHand} {item.Unit} on hand.";
        ChangeEntry.TextChanged += (_, _) => UpdatePreview();
    }

    private void UpdatePreview()
    {
        if (int.TryParse(ChangeEntry.Text, out int change))
        {
            int resulting = _item.QuantityOnHand + change;
            PreviewLabel.Text = $"Resulting quantity: {resulting} {_item.Unit}";
        }
        else
        {
            PreviewLabel.Text = "";
        }
    }

    private async void OnSaveClicked(object? sender, EventArgs e)
    {
        ErrorLabel.IsVisible = false;

        if (!int.TryParse(ChangeEntry.Text, out int change) || change == 0)
        {
            ShowError("Enter a non-zero quantity change.");
            return;
        }
        if (_item.QuantityOnHand + change < 0)
        {
            ShowError("This adjustment would result in negative stock.");
            return;
        }

        try
        {
            await _api.AdjustStockAsync(_item.Id, new AdjustStockRequest
            {
                QuantityChange = change,
                Reason = string.IsNullOrWhiteSpace(ReasonEntry.Text) ? null : ReasonEntry.Text.Trim()
            });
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
