using DentalClinic.App.Services;
using DentalClinic.Shared;

namespace DentalClinic.App.Views;

/// <summary>Display wrapper for one peripheral/equipment row.</summary>
public record PeripheralRowItem(PeripheralDto Dto, bool CanEdit)
{
    public string SubText => string.Join(" · ", new[] { Dto.Location, Dto.SerialNumber }.Where(s => !string.IsNullOrWhiteSpace(s)));
    public string MaintenanceText => Dto.LastMaintenanceDate is DateTime d ? $"Serviced {d:MMM d, yyyy}" : "";

    public Color StatusColor => Dto.Status switch
    {
        PeripheralStatus.Active => Color.FromArgb("#12B76A"),
        PeripheralStatus.UnderMaintenance => Color.FromArgb("#F79009"),
        _ => Color.FromArgb("#98A0B3")
    };
    public Color StatusSoft => Dto.Status switch
    {
        PeripheralStatus.Active => Color.FromArgb("#E7F7EF"),
        PeripheralStatus.UnderMaintenance => Color.FromArgb("#FEF4E6"),
        _ => Color.FromArgb("#F0F1F5")
    };
}

public partial class PeripheralsPage : ContentPage
{
    private readonly ApiClient _api;

    public PeripheralsPage(ApiClient api)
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
            var peripherals = await _api.GetPeripheralsAsync();
            bool canEdit = _api.Session.Role is UserRole.Admin or UserRole.Dentist;
            List.ItemsSource = peripherals.Select(p => new PeripheralRowItem(p, canEdit)).ToList();
        }
        catch (ApiException ex)
        {
            await DisplayAlert("Error", ex.Message, "OK");
        }
    }

    private async void OnAddClicked(object? sender, TappedEventArgs e)
    {
        var page = new PeripheralEditPage(_api, null);
        page.Saved += async (_, _) => await LoadAsync();
        await Navigation.PushModalAsync(page);
    }

    private async void OnEditClicked(object? sender, EventArgs e)
    {
        if ((sender as Button)?.CommandParameter is not PeripheralRowItem item) return;
        var page = new PeripheralEditPage(_api, item.Dto);
        page.Saved += async (_, _) => await LoadAsync();
        await Navigation.PushModalAsync(page);
    }
}
