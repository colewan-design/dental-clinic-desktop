using DentalClinic.App.Services;
using DentalClinic.Shared;

namespace DentalClinic.App.Views;

/// <summary>Display wrapper for one invoice row.</summary>
public record InvoiceRowItem(InvoiceDto Dto)
{
    public string DateText => Dto.IssuedDate.ToString("MMM d, yyyy");
    public string BalanceText => $"₱{Dto.Balance:N2}";
    public Color BalanceColor => Dto.Balance > 0 ? Color.FromArgb("#F04438") : Color.FromArgb("#1B2437");

    public Color StatusColor => Dto.Status switch
    {
        InvoiceStatus.Paid => Color.FromArgb("#12B76A"),
        InvoiceStatus.PartiallyPaid => Color.FromArgb("#F79009"),
        InvoiceStatus.Cancelled => Color.FromArgb("#98A0B3"),
        _ => Color.FromArgb("#F04438")
    };
    public Color StatusSoft => Dto.Status switch
    {
        InvoiceStatus.Paid => Color.FromArgb("#E7F7EF"),
        InvoiceStatus.PartiallyPaid => Color.FromArgb("#FEF4E6"),
        InvoiceStatus.Cancelled => Color.FromArgb("#F0F1F5"),
        _ => Color.FromArgb("#FDECEB")
    };
}

public partial class InvoicesPage : ContentPage
{
    private readonly ApiClient _api;

    public InvoicesPage(ApiClient api)
    {
        InitializeComponent();
        _api = api;
        AddButton.IsVisible = _api.Session.CanManageBilling;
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
            var invoices = await _api.GetInvoicesAsync(take: 100);
            List.ItemsSource = invoices.Select(i => new InvoiceRowItem(i)).ToList();
        }
        catch (ApiException ex)
        {
            await DisplayAlert("Error", ex.Message, "OK");
        }
    }

    private async void OnAddClicked(object? sender, TappedEventArgs e)
    {
        var page = new InvoiceEditPage(_api);
        page.Saved += async (_, _) => await LoadAsync();
        await Navigation.PushModalAsync(page);
    }

    private async void OnRowTapped(object? sender, TappedEventArgs e)
    {
        if (e.Parameter is not InvoiceRowItem item) return;
        var page = new InvoiceDetailPage(_api, item.Dto.Id);
        page.Saved += async (_, _) => await LoadAsync();
        await Navigation.PushModalAsync(page);
    }
}
