using DentalClinic.App.Services;
using DentalClinic.App.Views;

namespace DentalClinic.App;

public partial class AppShell : Shell
{
    private readonly ApiClient _api;
    private readonly Dictionary<string, (Border Pill, Label Text)> _navRows;

    public AppShell(ApiClient api)
    {
        InitializeComponent();
        _api = api;

        var name = api.Session.FullName ?? "";
        UserNameLabel.Text = name;
        UserRoleLabel.Text = api.Session.Role.ToString();
        AvatarLabel.Text = string.Concat(
            name.Split(' ', StringSplitOptions.RemoveEmptyEntries)
                .Take(2).Select(w => char.ToUpperInvariant(w[0])));

        // Each ShellContent gets its own page instance up front (matching the pattern already
        // proven by the original Patients/Reservations tabs); OnAppearing still only fires when
        // Shell actually navigates to that route, so this costs just page construction, not data loads.
        DashboardContent.Content = new DashboardPage(_api);
        ReservationsContent.Content = new AppointmentsPage(_api);
        PatientsContent.Content = new PatientsPage(_api);
        TreatmentsContent.Content = new TreatmentsPage(_api);
        StaffContent.Content = new StaffPage(_api);
        AccountsContent.Content = new AccountsPage(_api);
        SalesContent.Content = new InvoicesPage(_api);
        PurchasesContent.Content = new PurchasesPage(_api);
        PaymentMethodsContent.Content = new PaymentMethodsPage(_api);
        StocksContent.Content = new StocksPage(_api);
        PeripheralsContent.Content = new PeripheralsPage(_api);
        ReportsContent.Content = new ReportsPage(_api);
        SupportContent.Content = new SupportTicketsPage(_api);

        _navRows = new Dictionary<string, (Border, Label)>
        {
            ["dashboard"] = (Pill_dashboard, Text_dashboard),
            ["reservations"] = (Pill_reservations, Text_reservations),
            ["patients"] = (Pill_patients, Text_patients),
            ["treatments"] = (Pill_treatments, Text_treatments),
            ["staff"] = (Pill_staff, Text_staff),
            ["accounts"] = (Pill_accounts, Text_accounts),
            ["sales"] = (Pill_sales, Text_sales),
            ["purchases"] = (Pill_purchases, Text_purchases),
            ["paymentmethods"] = (Pill_paymentmethods, Text_paymentmethods),
            ["stocks"] = (Pill_stocks, Text_stocks),
            ["peripherals"] = (Pill_peripherals, Text_peripherals),
            ["reports"] = (Pill_reports, Text_reports),
            ["support"] = (Pill_support, Text_support),
        };

        DimRow("staff", !_api.Session.CanManageStaff);
        DimRow("reports", !_api.Session.CanViewReports);

        SetSelected("dashboard");
    }

    private async void OnNavTapped(object? sender, TappedEventArgs e)
    {
        if (e.Parameter is not string key) return;
        if (key == "staff" && !_api.Session.CanManageStaff) return;
        if (key == "reports" && !_api.Session.CanViewReports) return;

        SetSelected(key);
        await Shell.Current.GoToAsync($"//{key}");
    }

    private void SetSelected(string key)
    {
        foreach (var (rowKey, (pill, text)) in _navRows)
        {
            bool selected = rowKey == key;
            pill.BackgroundColor = selected ? (Color)Application.Current!.Resources["PrimarySoft"] : Colors.Transparent;
            text.TextColor = selected ? (Color)Application.Current!.Resources["Primary"] : (Color)Application.Current!.Resources["InkSoft"];
            text.FontAttributes = selected ? FontAttributes.Bold : FontAttributes.None;
        }
    }

    private void DimRow(string key, bool dim)
    {
        if (!_navRows.TryGetValue(key, out var row)) return;
        row.Pill.Opacity = dim ? 0.4 : 1.0;
    }

    private void OnLogoutClicked(object? sender, EventArgs e)
    {
        _api.Logout();
        if (Window is not null)
            Window.Page = new LoginPage(_api);
    }
}
