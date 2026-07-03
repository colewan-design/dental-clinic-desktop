using DentalClinic.App.Controls;
using DentalClinic.App.Services;
using DentalClinic.Shared;

namespace DentalClinic.App.Views;

public partial class DashboardPage : ContentPage
{
    private readonly ApiClient _api;
    private readonly BarChartDrawable _revenueDrawable = new();
    private readonly DonutChartDrawable _statusDrawable = new();

    public DashboardPage(ApiClient api)
    {
        InitializeComponent();
        _api = api;
        RevenueChart.Drawable = _revenueDrawable;
        StatusChart.Drawable = _statusDrawable;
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
            var summary = await _api.GetDashboardSummaryAsync();

            TotalPatientsLabel.Text = summary.TotalPatients.ToString();
            TodayApptsLabel.Text = summary.TodayAppointments.ToString();
            RevenueLabel.Text = $"₱{summary.RevenueThisMonth:N0}";

            OutstandingLabel.Text = $"₱{summary.OutstandingBalance:N0}";
            OutstandingLabel.TextColor = summary.OutstandingBalance > 0
                ? Color.FromArgb("#F04438") : Color.FromArgb("#1B2437");

            LowStockLabel.Text = summary.LowStockCount.ToString();
            LowStockLabel.TextColor = summary.LowStockCount > 0
                ? Color.FromArgb("#F79009") : Color.FromArgb("#1B2437");

            OpenTicketsLabel.Text = summary.OpenTickets.ToString();

            _revenueDrawable.Data = summary.RevenueLast7Days
                .Select(p => (p.Date.ToString("ddd"), p.Revenue)).ToList();
            _revenueDrawable.BarColor = Color.FromArgb("#4E5BE6");
            _revenueDrawable.GridColor = Color.FromArgb("#E9EBF3");
            _revenueDrawable.TextColor = Color.FromArgb("#5A6478");
            RevenueChart.Invalidate();

            BuildStatusChart(summary.AppointmentStatusBreakdown);

            var today = DateTime.Today;
            var appointments = await _api.GetAppointmentsAsync(today, today.AddDays(1));
            TodayList.ItemsSource = appointments
                .OrderBy(a => a.Start)
                .Select(a => new DashboardScheduleItem($"{a.Start:h:mm tt}  {a.PatientName}", a.DentistName))
                .ToList();
            TodayList.ItemTemplate = ScheduleTemplate();

            var lowStock = await _api.GetStockItemsAsync(lowStockOnly: true);
            LowStockList.ItemsSource = lowStock
                .Select(s => new DashboardScheduleItem(s.Name, $"{s.QuantityOnHand} {s.Unit} on hand"))
                .ToList();
            LowStockList.ItemTemplate = ScheduleTemplate();
        }
        catch (ApiException ex)
        {
            await DisplayAlert("Error", ex.Message, "OK");
        }
    }

    private void BuildStatusChart(List<AppointmentStatusCountDto> breakdown)
    {
        (Color Color, string Label) ColorFor(AppointmentStatus s) => s switch
        {
            AppointmentStatus.Scheduled => (Color.FromArgb("#4E5BE6"), "Scheduled"),
            AppointmentStatus.Completed => (Color.FromArgb("#12B76A"), "Completed"),
            AppointmentStatus.Cancelled => (Color.FromArgb("#F04438"), "Cancelled"),
            _ => (Color.FromArgb("#98A0B3"), "No-show")
        };

        _statusDrawable.Segments = breakdown
            .Select(b => (ColorFor(b.Status).Label, (double)b.Count, ColorFor(b.Status).Color))
            .ToList();
        _statusDrawable.HoleColor = Colors.White;
        StatusChart.Invalidate();

        StatusLegend.Children.Clear();
        foreach (var b in breakdown)
        {
            var (color, label) = ColorFor(b.Status);
            var swatch = new BoxView { Color = color, WidthRequest = 10, HeightRequest = 10, CornerRadius = 2, VerticalOptions = LayoutOptions.Center };
            var text = new Label { Text = $"{label} ({b.Count})", FontSize = 11, TextColor = Color.FromArgb("#5A6478"), VerticalOptions = LayoutOptions.Center, Margin = new Thickness(4, 2, 10, 2) };
            StatusLegend.Children.Add(new HorizontalStackLayout { Children = { swatch, text } });
        }
    }

    private static DataTemplate ScheduleTemplate() => new(() =>
    {
        var title = new Label { FontSize = 13, FontAttributes = FontAttributes.Bold, TextColor = Color.FromArgb("#1B2437") };
        title.SetBinding(Label.TextProperty, nameof(DashboardScheduleItem.Title));
        var subtitle = new Label { FontSize = 11, TextColor = Color.FromArgb("#98A0B3") };
        subtitle.SetBinding(Label.TextProperty, nameof(DashboardScheduleItem.Subtitle));
        return new VerticalStackLayout { Spacing = 1, Margin = new Thickness(0, 4), Children = { title, subtitle } };
    });
}

/// <summary>Minimal display row for the dashboard's mini lists.</summary>
public record DashboardScheduleItem(string Title, string Subtitle);
