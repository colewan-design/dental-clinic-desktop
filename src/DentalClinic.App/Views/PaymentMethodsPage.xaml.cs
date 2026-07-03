using DentalClinic.App.Services;
using DentalClinic.Shared;

namespace DentalClinic.App.Views;

/// <summary>Display wrapper for one payment method row.</summary>
public record PaymentMethodRowItem(PaymentMethodDto Dto)
{
    public string ActiveText => Dto.IsActive ? "Active" : "Inactive";
    public Color ActiveColor => Dto.IsActive ? Color.FromArgb("#12B76A") : Color.FromArgb("#98A0B3");
    public Color ActiveSoft => Dto.IsActive ? Color.FromArgb("#E7F7EF") : Color.FromArgb("#F0F1F5");
}

public partial class PaymentMethodsPage : ContentPage
{
    private readonly ApiClient _api;

    public PaymentMethodsPage(ApiClient api)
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
            var methods = await _api.GetPaymentMethodsAsync();
            List.ItemsSource = methods.Select(m => new PaymentMethodRowItem(m)).ToList();
        }
        catch (ApiException ex)
        {
            await DisplayAlert("Error", ex.Message, "OK");
        }
    }

    private async void OnAddClicked(object? sender, TappedEventArgs e)
    {
        var page = new PaymentMethodEditPage(_api, null);
        page.Saved += async (_, _) => await LoadAsync();
        await Navigation.PushModalAsync(page);
    }

    private async void OnRowTapped(object? sender, TappedEventArgs e)
    {
        if (e.Parameter is not PaymentMethodRowItem item) return;
        var page = new PaymentMethodEditPage(_api, item.Dto);
        page.Saved += async (_, _) => await LoadAsync();
        await Navigation.PushModalAsync(page);
    }
}
