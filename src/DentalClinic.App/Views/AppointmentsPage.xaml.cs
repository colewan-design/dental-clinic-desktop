using DentalClinic.App.Services;
using DentalClinic.Shared;

namespace DentalClinic.App.Views;

/// <summary>Display wrapper for one appointment row.</summary>
public record AppointmentItem(AppointmentDto Appointment)
{
    public string TimeText => $"{Appointment.Start:h:mm tt} – {Appointment.End:h:mm tt}";
    public string PatientName => Appointment.PatientName;
    public string Detail => $"{Appointment.DentistName}{(string.IsNullOrWhiteSpace(Appointment.Reason) ? "" : " · " + Appointment.Reason)}";
    public string StatusText => Appointment.Status.ToString();
    public bool IsScheduled => Appointment.Status == AppointmentStatus.Scheduled;
    public Color StatusColor => Appointment.Status switch
    {
        AppointmentStatus.Scheduled => Color.FromArgb("#4E5BE6"),
        AppointmentStatus.Completed => Color.FromArgb("#12B76A"),
        AppointmentStatus.Cancelled => Color.FromArgb("#F04438"),
        _ => Color.FromArgb("#98A0B3")
    };
    public Color StatusSoft => Appointment.Status switch
    {
        AppointmentStatus.Scheduled => Color.FromArgb("#EEF0FF"),
        AppointmentStatus.Completed => Color.FromArgb("#E7F7EF"),
        AppointmentStatus.Cancelled => Color.FromArgb("#FDECEB"),
        _ => Color.FromArgb("#F0F1F5")
    };
}

public partial class AppointmentsPage : ContentPage
{
    private readonly ApiClient _api;

    public AppointmentsPage(ApiClient api)
    {
        InitializeComponent();
        _api = api;
        DayPicker.Date = DateTime.Today;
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
            var day = DayPicker.Date ?? DateTime.Today;
            var appointments = await _api.GetAppointmentsAsync(day, day.AddDays(1));
            AppointmentList.ItemsSource = appointments.Select(a => new AppointmentItem(a)).ToList();
        }
        catch (ApiException ex)
        {
            await DisplayAlert("Error", ex.Message, "OK");
        }
    }

    private async void OnDaySelected(object? sender, DateChangedEventArgs e) => await LoadAsync();

    private async void OnTodayClicked(object? sender, EventArgs e)
    {
        DayPicker.Date = DateTime.Today;
        await LoadAsync();
    }

    private async void OnAddClicked(object? sender, TappedEventArgs e)
    {
        var page = new AppointmentEditPage(_api, DayPicker.Date ?? DateTime.Today);
        page.Saved += async (_, _) => await LoadAsync();
        await Shell.Current.Navigation.PushModalAsync(page);
    }

    private async void OnCompleteClicked(object? sender, EventArgs e) =>
        await SetStatusAsync(sender, AppointmentStatus.Completed);

    private async void OnCancelApptClicked(object? sender, EventArgs e) =>
        await SetStatusAsync(sender, AppointmentStatus.Cancelled);

    private async Task SetStatusAsync(object? sender, AppointmentStatus status)
    {
        if ((sender as Button)?.CommandParameter is not AppointmentItem item) return;
        try
        {
            await _api.SetAppointmentStatusAsync(item.Appointment.Id, status);
            await LoadAsync();
        }
        catch (ApiException ex)
        {
            await DisplayAlert("Error", ex.Message, "OK");
        }
    }
}
