using DentalClinic.App.Services;
using DentalClinic.Shared;

namespace DentalClinic.App.Views;

public partial class PeripheralEditPage : ContentPage
{
    private readonly ApiClient _api;
    private readonly PeripheralDto? _existing;

    public event EventHandler? Saved;

    public PeripheralEditPage(ApiClient api, PeripheralDto? existing)
    {
        InitializeComponent();
        _api = api;
        _existing = existing;

        HeaderLabel.Text = existing is null ? "New peripheral" : "Edit peripheral";
        StatusPicker.ItemsSource = Enum.GetValues<PeripheralStatus>().Select(s => s.ToString()).ToList();

        if (existing is not null)
        {
            NameEntry.Text = existing.Name;
            SerialEntry.Text = existing.SerialNumber;
            LocationEntry.Text = existing.Location;
            StatusPicker.SelectedIndex = (int)existing.Status;
            PurchaseDatePicker.Date = existing.PurchaseDate ?? DateTime.Today;
            MaintenanceDatePicker.Date = existing.LastMaintenanceDate ?? DateTime.Today;
            NotesEditor.Text = existing.Notes;
        }
        else
        {
            StatusPicker.SelectedIndex = 0;
            PurchaseDatePicker.Date = DateTime.Today;
            MaintenanceDatePicker.Date = DateTime.Today;
        }
    }

    private async void OnSaveClicked(object? sender, EventArgs e)
    {
        ErrorLabel.IsVisible = false;
        if (string.IsNullOrWhiteSpace(NameEntry.Text))
        {
            ShowError("Name is required.");
            return;
        }

        var dto = new PeripheralDto
        {
            Id = _existing?.Id ?? 0,
            Name = NameEntry.Text.Trim(),
            SerialNumber = string.IsNullOrWhiteSpace(SerialEntry.Text) ? null : SerialEntry.Text.Trim(),
            Location = string.IsNullOrWhiteSpace(LocationEntry.Text) ? null : LocationEntry.Text.Trim(),
            Status = Enum.GetValues<PeripheralStatus>()[StatusPicker.SelectedIndex],
            PurchaseDate = PurchaseDatePicker.Date,
            LastMaintenanceDate = MaintenanceDatePicker.Date,
            Notes = string.IsNullOrWhiteSpace(NotesEditor.Text) ? null : NotesEditor.Text.Trim()
        };

        try
        {
            await _api.SavePeripheralAsync(dto);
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
