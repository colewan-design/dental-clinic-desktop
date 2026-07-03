using DentalClinic.App.Controls;
using DentalClinic.App.Services;
using DentalClinic.Shared;
using Microsoft.Maui.Controls.Shapes;

namespace DentalClinic.App.Views;

/// <summary>Display wrapper for one history entry in the tooth timeline.</summary>
public record ToothHistoryItem(string Title, string DateText, string Subtitle, string? Notes)
{
    public bool HasNotes => !string.IsNullOrWhiteSpace(Notes);
}

public partial class PatientDetailPage : ContentPage
{
    private readonly ApiClient _api;
    private readonly int _patientId;
    private readonly OdontogramDrawable _drawable = new();

    private PatientDto? _patient;
    private Dictionary<int, ToothRecordDto> _chart = [];

    public PatientDetailPage(ApiClient api, int patientId)
    {
        InitializeComponent();
        _api = api;
        _patientId = patientId;
        OdontogramView.Drawable = _drawable;
        BuildLegend();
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
            _patient = await _api.GetPatientAsync(_patientId);
            var records = await _api.GetToothChartAsync(_patientId);
            var appointments = await _api.GetAppointmentsAsync(patientId: _patientId, take: 250);
            _chart = records.ToDictionary(r => r.ToothNumber);

            NameLabel.Text = _patient.FullName;
            AvatarLabel.Text = GetInitials(_patient.FullName);
            MetaLabel.Text = $"{_patient.Age} yrs · DOB {_patient.DateOfBirth:MMM d, yyyy}";
            InsuranceLabel.Text = string.IsNullOrWhiteSpace(_patient.InsuranceProvider)
                ? "No insurance on file"
                : $"{_patient.InsuranceProvider} {_patient.InsuranceNumber}".Trim();
            PhoneValueLabel.Text = string.IsNullOrWhiteSpace(_patient.Phone) ? "No phone saved" : _patient.Phone;

            var lastVisit = appointments
                .Where(a => a.Status == AppointmentStatus.Completed)
                .OrderByDescending(a => a.Start)
                .FirstOrDefault();
            var nextVisit = appointments
                .Where(a => a.Status == AppointmentStatus.Scheduled && a.Start >= DateTime.Now)
                .OrderBy(a => a.Start)
                .FirstOrDefault();
            var provider = lastVisit?.DentistName ?? appointments
                .OrderByDescending(a => a.Start)
                .Select(a => a.DentistName)
                .FirstOrDefault();

            ProviderLabel.Text = string.IsNullOrWhiteSpace(provider) ? "Unassigned" : provider;
            CoverageLabel.Text = string.IsNullOrWhiteSpace(_patient.InsuranceProvider) ? "No insurance" : _patient.InsuranceProvider!;
            CoverageHintLabel.Text = string.IsNullOrWhiteSpace(_patient.InsuranceNumber)
                ? "Plan details unavailable"
                : $"Policy {_patient.InsuranceNumber}";
            LastVisitLabel.Text = lastVisit?.Start.ToString("MMM d, yyyy") ?? "No visit yet";
            NextVisitLabel.Text = nextVisit?.Start.ToString("MMM d, yyyy") ?? "Set date";

            bool hasAllergies = !string.IsNullOrWhiteSpace(_patient.Allergies) &&
                                !_patient.Allergies.Equals("none known", StringComparison.OrdinalIgnoreCase);
            AllergyBadge.IsVisible = hasAllergies;
            AllergyLabel.FormattedText = new FormattedString
            {
                Spans =
                {
                    new Span { Text = "", FontFamily = "Segoe MDL2 Assets" },
                    new Span { Text = $" Allergies: {_patient.Allergies}" }
                }
            };

            _drawable.Records = _chart;
            OdontogramView.Invalidate();

            if (_drawable.SelectedTooth is int tooth)
                await ShowToothAsync(tooth);
        }
        catch (ApiException ex)
        {
            await DisplayAlert("Error", ex.Message, "OK");
        }
    }

    // ---------- odontogram interaction ----------

    private async void OnOdontogramTapped(object? sender, TappedEventArgs e)
    {
        if (e.GetPosition(OdontogramView) is not Point p) return;
        if (_drawable.HitTest(p) is not int tooth) return;

        _drawable.SelectedTooth = tooth;
        OdontogramView.Invalidate();
        await ShowToothAsync(tooth);
    }

    private async Task ShowToothAsync(int fdi)
    {
        string number = NotationSwitch.IsToggled
            ? $"#{ToothNotation.FdiToUniversal(fdi)} (Universal)"
            : $"#{fdi} (FDI)";
        ToothTitleLabel.Text = $"Tooth {number} - {ToothNotation.ToothName(fdi)}";

        var record = _chart.GetValueOrDefault(fdi);
        var condition = record?.Condition ?? ToothCondition.Healthy;
        ToothConditionLabel.Text = record is null
            ? "Current condition: Healthy (no records)"
            : $"Current condition: {ConditionStyle.Label(condition)}";

        AddEntryButton.IsVisible = _api.Session.CanEditTreatments;
        HistoryEmptyLabel.Text = "No treatments recorded for this tooth yet.";

        try
        {
            var history = await _api.GetToothHistoryAsync(_patientId, fdi);
            HistoryList.ItemsSource = history.Select(h => new ToothHistoryItem(
                Title: h.Procedure + (h.Surface == ToothSurface.None ? "" : $" · {h.Surface}"),
                DateText: h.Date.ToString("MMM d, yyyy"),
                Subtitle: $"{h.DentistName} -> {ConditionStyle.Label(h.ConditionAfter)}",
                Notes: h.Notes)).ToList();
        }
        catch (ApiException ex)
        {
            await DisplayAlert("Error", ex.Message, "OK");
        }
    }

    private void OnNotationToggled(object? sender, ToggledEventArgs e)
    {
        _drawable.UseUniversalNumbers = e.Value;
        OdontogramView.Invalidate();
        if (_drawable.SelectedTooth is int tooth)
            _ = ShowToothAsync(tooth);
    }

    // ---------- actions ----------

    private async void OnAddEntryClicked(object? sender, TappedEventArgs e)
    {
        if (_drawable.SelectedTooth is not int tooth) return;
        var page = new ToothEntryPage(_api, _patientId, tooth);
        page.Saved += async (_, _) => await LoadAsync();
        await Shell.Current.Navigation.PushModalAsync(page);
    }

    private async void OnEditPatientClicked(object? sender, TappedEventArgs e)
    {
        if (_patient is null) return;
        await Shell.Current.Navigation.PushAsync(new PatientEditPage(_api, _patient));
    }

    private void BuildLegend()
    {
        foreach (var condition in ConditionStyle.All)
        {
            var swatch = new BoxView
            {
                Color = ConditionStyle.AccentColor(condition),
                WidthRequest = 10,
                HeightRequest = 10,
                CornerRadius = 5,
                VerticalOptions = LayoutOptions.Center
            };
            var label = new Label
            {
                Text = ConditionStyle.Label(condition),
                FontSize = 11,
                TextColor = Color.FromArgb("#5A6478"),
                VerticalOptions = LayoutOptions.Center,
                Margin = new Thickness(6, 0, 0, 0)
            };
            Legend.Children.Add(new Border
            {
                StrokeThickness = 0,
                Background = new SolidColorBrush(ConditionStyle.FillColor(condition)),
                StrokeShape = new RoundRectangle { CornerRadius = 999 },
                Padding = new Thickness(10, 6),
                Margin = new Thickness(0, 0, 8, 8),
                Content = new HorizontalStackLayout
                {
                    Spacing = 0,
                    Children = { swatch, label }
                }
            });
        }
    }

    private static string GetInitials(string fullName)
    {
        var parts = fullName.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return parts.Length switch
        {
            0 => "?",
            1 => parts[0][..1].ToUpperInvariant(),
            _ => string.Concat(parts[0][0], parts[^1][0]).ToUpperInvariant()
        };
    }
}
