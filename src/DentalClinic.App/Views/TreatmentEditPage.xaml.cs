using DentalClinic.App.Services;
using DentalClinic.Shared;

namespace DentalClinic.App.Views;

public partial class TreatmentEditPage : ContentPage
{
    private readonly ApiClient _api;
    private readonly TreatmentTypeDto? _existing;

    public event EventHandler? Saved;

    public TreatmentEditPage(ApiClient api, TreatmentTypeDto? existing)
    {
        InitializeComponent();
        _api = api;
        _existing = existing;

        HeaderLabel.Text = existing is null ? "New treatment" : "Edit treatment";

        CategoryPicker.ItemsSource = Enum.GetValues<TreatmentCategory>().Select(c => c.ToString()).ToList();
        ProcedurePicker.ItemsSource = new List<string> { "(None)" }
            .Concat(Enum.GetValues<ProcedureType>().Select(p => p.ToString())).ToList();

        if (existing is not null)
        {
            NameEntry.Text = existing.Name;
            DescriptionEditor.Text = existing.Description;
            CategoryPicker.SelectedIndex = (int)existing.Category;
            ProcedurePicker.SelectedIndex = existing.LinkedProcedure is null ? 0 : (int)existing.LinkedProcedure + 1;
            PriceEntry.Text = existing.DefaultPrice.ToString("0.##");
            ActiveRow.IsVisible = true;
            ActiveSwitch.IsToggled = existing.IsActive;
        }
        else
        {
            CategoryPicker.SelectedIndex = 0;
            ProcedurePicker.SelectedIndex = 0;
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
        if (!decimal.TryParse(PriceEntry.Text, out decimal price) || price < 0)
        {
            ShowError("Enter a valid price.");
            return;
        }

        var dto = new TreatmentTypeDto
        {
            Id = _existing?.Id ?? 0,
            Name = NameEntry.Text.Trim(),
            Description = string.IsNullOrWhiteSpace(DescriptionEditor.Text) ? null : DescriptionEditor.Text.Trim(),
            Category = Enum.GetValues<TreatmentCategory>()[CategoryPicker.SelectedIndex],
            LinkedProcedure = ProcedurePicker.SelectedIndex == 0
                ? null
                : Enum.GetValues<ProcedureType>()[ProcedurePicker.SelectedIndex - 1],
            DefaultPrice = price,
            IsActive = _existing is null || ActiveSwitch.IsToggled
        };

        try
        {
            await _api.SaveTreatmentTypeAsync(dto);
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
