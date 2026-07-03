using DentalClinic.App.Services;
using DentalClinic.Shared;

namespace DentalClinic.App.Views;

/// <summary>Display wrapper for one treatment catalog row.</summary>
public record TreatmentRowItem(TreatmentTypeDto Dto)
{
    public bool HasDescription => !string.IsNullOrWhiteSpace(Dto.Description);
    public string PriceText => $"₱{Dto.DefaultPrice:N2}";

    public Color CategoryColor => Dto.Category == TreatmentCategory.Cosmetic
        ? Color.FromArgb("#17C964") : Color.FromArgb("#4E5BE6");
    public Color CategorySoft => Dto.Category == TreatmentCategory.Cosmetic
        ? Color.FromArgb("#E7FBEF") : Color.FromArgb("#EEF0FF");

    public string ActiveText => Dto.IsActive ? "Active" : "Inactive";
    public Color ActiveColor => Dto.IsActive ? Color.FromArgb("#12B76A") : Color.FromArgb("#98A0B3");
    public Color ActiveSoft => Dto.IsActive ? Color.FromArgb("#E7F7EF") : Color.FromArgb("#F0F1F5");
}

public partial class TreatmentsPage : ContentPage
{
    private readonly ApiClient _api;

    public TreatmentsPage(ApiClient api)
    {
        InitializeComponent();
        _api = api;
        AddButton.IsVisible = _api.Session.CanEditTreatments;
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
            var treatments = await _api.GetTreatmentTypesAsync();
            List.ItemsSource = treatments.Select(t => new TreatmentRowItem(t)).ToList();
        }
        catch (ApiException ex)
        {
            await DisplayAlert("Error", ex.Message, "OK");
        }
    }

    private async void OnAddClicked(object? sender, TappedEventArgs e)
    {
        var page = new TreatmentEditPage(_api, null);
        page.Saved += async (_, _) => await LoadAsync();
        await Navigation.PushModalAsync(page);
    }

    private async void OnRowTapped(object? sender, TappedEventArgs e)
    {
        if (e.Parameter is not TreatmentRowItem item) return;
        if (!_api.Session.CanEditTreatments) return;
        var page = new TreatmentEditPage(_api, item.Dto);
        page.Saved += async (_, _) => await LoadAsync();
        await Navigation.PushModalAsync(page);
    }
}
