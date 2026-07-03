using DentalClinic.App.Services;
using DentalClinic.Shared;

namespace DentalClinic.App.Views;

public partial class PatientEditPage : ContentPage
{
    private readonly ApiClient _api;
    private readonly PatientDto? _existing;

    public PatientEditPage(ApiClient api, PatientDto? existing)
    {
        InitializeComponent();
        _api = api;
        _existing = existing;

        if (existing is null)
        {
            DobPicker.Date = DateTime.Today.AddYears(-30);
            return;
        }

        HeaderLabel.Text = $"Edit {existing.FullName}";
        FirstNameEntry.Text = existing.FirstName;
        LastNameEntry.Text = existing.LastName;
        DobPicker.Date = existing.DateOfBirth;
        PhoneEntry.Text = existing.Phone;
        EmailEntry.Text = existing.Email;
        AddressEntry.Text = existing.Address;
        AllergiesEntry.Text = existing.Allergies;
        MedicalNotesEditor.Text = existing.MedicalNotes;
        InsuranceProviderEntry.Text = existing.InsuranceProvider;
        InsuranceNumberEntry.Text = existing.InsuranceNumber;
    }

    private async void OnSaveClicked(object? sender, EventArgs e)
    {
        ErrorLabel.IsVisible = false;
        if (string.IsNullOrWhiteSpace(FirstNameEntry.Text) || string.IsNullOrWhiteSpace(LastNameEntry.Text))
        {
            ErrorLabel.Text = "First and last name are required.";
            ErrorLabel.IsVisible = true;
            return;
        }

        var dto = new PatientDto
        {
            Id = _existing?.Id ?? 0,
            FirstName = FirstNameEntry.Text.Trim(),
            LastName = LastNameEntry.Text.Trim(),
            DateOfBirth = DobPicker.Date ?? DateTime.Today.AddYears(-30),
            Phone = PhoneEntry.Text?.Trim(),
            Email = EmailEntry.Text?.Trim(),
            Address = AddressEntry.Text?.Trim(),
            Allergies = AllergiesEntry.Text?.Trim(),
            MedicalNotes = MedicalNotesEditor.Text?.Trim(),
            InsuranceProvider = InsuranceProviderEntry.Text?.Trim(),
            InsuranceNumber = InsuranceNumberEntry.Text?.Trim()
        };

        try
        {
            await _api.SavePatientAsync(dto);
            await Shell.Current.Navigation.PopAsync();
        }
        catch (ApiException ex)
        {
            ErrorLabel.Text = ex.Message;
            ErrorLabel.IsVisible = true;
        }
    }

    private async void OnCancelClicked(object? sender, EventArgs e) =>
        await Shell.Current.Navigation.PopAsync();
}
