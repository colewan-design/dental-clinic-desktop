using DentalClinic.App.Services;
using DentalClinic.Shared;

namespace DentalClinic.App.Views;

public partial class AppointmentEditPage : ContentPage
{
    private static readonly (string Label, int Minutes)[] Durations =
        [("30 min", 30), ("45 min", 45), ("1 hour", 60), ("1.5 hours", 90), ("2 hours", 120)];

    private readonly ApiClient _api;
    private List<PatientDto> _patients = [];
    private List<UserDto> _dentists = [];

    public event EventHandler? Saved;

    public AppointmentEditPage(ApiClient api, DateTime day)
    {
        InitializeComponent();
        _api = api;
        DatePicker.Date = day;
        StartTimePicker.Time = new TimeSpan(9, 0, 0);
        DurationPicker.ItemsSource = Durations.Select(d => d.Label).ToList();
        DurationPicker.SelectedIndex = 2;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        try
        {
            _patients = await _api.SearchPatientsAsync();
            _dentists = await _api.GetDentistsAsync();
            PatientPicker.ItemsSource = _patients.Select(p => p.FullName).ToList();
            DentistPicker.ItemsSource = _dentists.Select(d => d.FullName).ToList();
            if (_patients.Count > 0) PatientPicker.SelectedIndex = 0;
            if (_dentists.Count > 0) DentistPicker.SelectedIndex = 0;
        }
        catch (ApiException ex)
        {
            await DisplayAlert("Error", ex.Message, "OK");
        }
    }

    private async void OnSaveClicked(object? sender, EventArgs e)
    {
        ErrorLabel.IsVisible = false;
        if (PatientPicker.SelectedIndex < 0 || DentistPicker.SelectedIndex < 0)
        {
            ErrorLabel.Text = "Choose a patient and a dentist.";
            ErrorLabel.IsVisible = true;
            return;
        }

        var start = (DatePicker.Date ?? DateTime.Today) + (StartTimePicker.Time ?? new TimeSpan(9, 0, 0));
        var request = new CreateAppointmentRequest
        {
            PatientId = _patients[PatientPicker.SelectedIndex].Id,
            DentistId = _dentists[DentistPicker.SelectedIndex].Id,
            Start = start,
            End = start.AddMinutes(Durations[DurationPicker.SelectedIndex].Minutes),
            Reason = ReasonEntry.Text?.Trim()
        };

        try
        {
            await _api.CreateAppointmentAsync(request);
            Saved?.Invoke(this, EventArgs.Empty);
            await Shell.Current.Navigation.PopModalAsync();
        }
        catch (ApiException ex)
        {
            ErrorLabel.Text = ex.Message;
            ErrorLabel.IsVisible = true;
        }
    }

    private async void OnCancelClicked(object? sender, EventArgs e) =>
        await Shell.Current.Navigation.PopModalAsync();
}
