using DentalClinic.App.Services;
using DentalClinic.Shared;

namespace DentalClinic.App.Views;

public partial class PurchaseEditPage : ContentPage
{
    private readonly ApiClient _api;

    public event EventHandler? Saved;

    public PurchaseEditPage(ApiClient api)
    {
        InitializeComponent();
        _api = api;
        CategoryPicker.ItemsSource = Enum.GetValues<PurchaseCategory>().Select(c => c.ToString()).ToList();
        CategoryPicker.SelectedIndex = 0;
        DatePicker.Date = DateTime.Today;
    }

    private async void OnSaveClicked(object? sender, EventArgs e)
    {
        ErrorLabel.IsVisible = false;

        if (string.IsNullOrWhiteSpace(VendorEntry.Text))
        {
            ShowError("Vendor is required.");
            return;
        }
        if (!decimal.TryParse(AmountEntry.Text, out decimal amount) || amount <= 0)
        {
            ShowError("Enter a valid amount.");
            return;
        }

        var request = new CreatePurchaseRequest
        {
            VendorName = VendorEntry.Text.Trim(),
            Category = Enum.GetValues<PurchaseCategory>()[CategoryPicker.SelectedIndex],
            Description = DescriptionEntry.Text?.Trim() ?? "",
            Amount = amount,
            PurchaseDate = DatePicker.Date,
            ReferenceNumber = string.IsNullOrWhiteSpace(ReferenceEntry.Text) ? null : ReferenceEntry.Text.Trim()
        };

        try
        {
            await _api.CreatePurchaseAsync(request);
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
