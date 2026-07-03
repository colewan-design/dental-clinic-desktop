using DentalClinic.App.Controls;
using DentalClinic.App.Services;
using DentalClinic.Shared;

namespace DentalClinic.App.Views;

public partial class ReportsPage : ContentPage
{
    private readonly ApiClient _api;
    private readonly BarChartDrawable _revenueDrawable = new();
    private readonly BarChartDrawable _patientsDrawable = new();
    private readonly DonutChartDrawable _categoryDrawable = new();

    public ReportsPage(ApiClient api)
    {
        InitializeComponent();
        _api = api;
        RevenueChart.Drawable = _revenueDrawable;
        PatientsChart.Drawable = _patientsDrawable;
        CategoryChart.Drawable = _categoryDrawable;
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
            var reports = await _api.GetReportsAsync();

            _revenueDrawable.Data = reports.RevenueByMonth.Select(m => (m.Month.Split(' ')[0], m.Revenue)).ToList();
            _revenueDrawable.BarColor = Color.FromArgb("#4E5BE6");
            _revenueDrawable.GridColor = Color.FromArgb("#E9EBF3");
            _revenueDrawable.TextColor = Color.FromArgb("#5A6478");
            RevenueChart.Invalidate();

            _patientsDrawable.Data = reports.NewPatientsByMonth.Select(m => (m.Month.Split(' ')[0], (decimal)m.Count)).ToList();
            _patientsDrawable.BarColor = Color.FromArgb("#17C964");
            _patientsDrawable.GridColor = Color.FromArgb("#E9EBF3");
            _patientsDrawable.TextColor = Color.FromArgb("#5A6478");
            PatientsChart.Invalidate();

            BuildCategoryChart(reports.RevenueByCategory);
            BuildTopTreatments(reports.TopTreatments);

            CompletionRateLabel.Text = $"{reports.AppointmentCompletionRate:P0}";
        }
        catch (ApiException ex)
        {
            await DisplayAlert("Error", ex.Message, "OK");
        }
    }

    private void BuildCategoryChart(List<CategoryRevenueDto> data)
    {
        Color ColorFor(TreatmentCategory c) => c == TreatmentCategory.Cosmetic
            ? Color.FromArgb("#17C964") : Color.FromArgb("#4E5BE6");

        _categoryDrawable.Segments = data.Select(d => (d.Category.ToString(), (double)d.Revenue, ColorFor(d.Category))).ToList();
        _categoryDrawable.HoleColor = Colors.White;
        CategoryChart.Invalidate();

        CategoryLegend.Children.Clear();
        foreach (var d in data)
        {
            var swatch = new BoxView { Color = ColorFor(d.Category), WidthRequest = 10, HeightRequest = 10, CornerRadius = 2, VerticalOptions = LayoutOptions.Center };
            var text = new Label { Text = $"{d.Category} (₱{d.Revenue:N0})", FontSize = 11, TextColor = Color.FromArgb("#5A6478"), VerticalOptions = LayoutOptions.Center, Margin = new Thickness(4, 2, 10, 2) };
            CategoryLegend.Children.Add(new HorizontalStackLayout { Children = { swatch, text } });
        }
    }

    private void BuildTopTreatments(List<TreatmentCountDto> treatments)
    {
        TopTreatmentsList.Children.Clear();
        int max = treatments.Count > 0 ? treatments.Max(t => t.Count) : 1;
        foreach (var t in treatments)
        {
            var label = new Label { Text = $"{t.TreatmentName} ({t.Count})", FontSize = 12, TextColor = Color.FromArgb("#1B2437") };
            var track = new Grid { HeightRequest = 8 };
            track.Add(new BoxView { Color = Color.FromArgb("#F0F1F5"), CornerRadius = 4, HeightRequest = 8, HorizontalOptions = LayoutOptions.Fill });
            track.Add(new BoxView
            {
                Color = Color.FromArgb("#4E5BE6"),
                CornerRadius = 4,
                HeightRequest = 8,
                HorizontalOptions = LayoutOptions.Start,
                WidthRequest = Math.Max(240.0 * t.Count / max, 6)
            });
            TopTreatmentsList.Children.Add(new VerticalStackLayout { Spacing = 4, Children = { label, track } });
        }
    }
}
