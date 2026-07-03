using DentalClinic.App.Services;
using DentalClinic.Shared;

namespace DentalClinic.App.Views;

/// <summary>Display wrapper for one staff row.</summary>
public record StaffRowItem(StaffDto Dto)
{
    public string Initials => string.Concat(
        Dto.FullName.Split(' ', StringSplitOptions.RemoveEmptyEntries).Take(2).Select(w => char.ToUpperInvariant(w[0])));
    public double RowOpacity => Dto.IsActive ? 1.0 : 0.6;
    public string ActiveText => Dto.IsActive ? "Active" : "Inactive";
    public Color ActiveColor => Dto.IsActive ? Color.FromArgb("#12B76A") : Color.FromArgb("#98A0B3");
    public Color ActiveSoft => Dto.IsActive ? Color.FromArgb("#E7F7EF") : Color.FromArgb("#F0F1F5");
}

public partial class StaffPage : ContentPage
{
    private readonly ApiClient _api;

    public StaffPage(ApiClient api)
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
            var staff = await _api.GetStaffAsync(includeInactive: true);
            List.ItemsSource = staff.Select(s => new StaffRowItem(s)).ToList();
        }
        catch (ApiException ex)
        {
            await DisplayAlert("Error", ex.Message, "OK");
        }
    }

    private async void OnAddClicked(object? sender, TappedEventArgs e)
    {
        var page = new StaffEditPage(_api, null);
        page.Saved += async (_, _) => await LoadAsync();
        await Navigation.PushModalAsync(page);
    }

    private async void OnRowTapped(object? sender, TappedEventArgs e)
    {
        if (e.Parameter is not StaffRowItem item) return;
        var page = new StaffEditPage(_api, item.Dto);
        page.Saved += async (_, _) => await LoadAsync();
        await Navigation.PushModalAsync(page);
    }
}
