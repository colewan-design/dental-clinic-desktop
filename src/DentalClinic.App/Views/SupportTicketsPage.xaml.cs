using DentalClinic.App.Services;
using DentalClinic.Shared;

namespace DentalClinic.App.Views;

/// <summary>Display wrapper for one support ticket row.</summary>
public record SupportTicketRowItem(SupportTicketDto Dto, bool CanManage)
{
    public string SubText => string.Join(" · ",
        new[] { Dto.PatientName, Dto.RaisedByName, Dto.CreatedDate.ToString("MMM d, yyyy") }
            .Where(s => !string.IsNullOrWhiteSpace(s)));

    public Color PriorityColor => Dto.Priority switch
    {
        SupportTicketPriority.Urgent or SupportTicketPriority.High => Color.FromArgb("#F04438"),
        SupportTicketPriority.Medium => Color.FromArgb("#F79009"),
        _ => Color.FromArgb("#98A0B3")
    };
    public Color PrioritySoft => Dto.Priority switch
    {
        SupportTicketPriority.Urgent or SupportTicketPriority.High => Color.FromArgb("#FDECEB"),
        SupportTicketPriority.Medium => Color.FromArgb("#FEF4E6"),
        _ => Color.FromArgb("#F0F1F5")
    };

    public Color StatusColor => Dto.Status switch
    {
        SupportTicketStatus.Open => Color.FromArgb("#4E5BE6"),
        SupportTicketStatus.InProgress => Color.FromArgb("#F79009"),
        SupportTicketStatus.Resolved => Color.FromArgb("#12B76A"),
        _ => Color.FromArgb("#98A0B3")
    };
    public Color StatusSoft => Dto.Status switch
    {
        SupportTicketStatus.Open => Color.FromArgb("#EEF0FF"),
        SupportTicketStatus.InProgress => Color.FromArgb("#FEF4E6"),
        SupportTicketStatus.Resolved => Color.FromArgb("#E7F7EF"),
        _ => Color.FromArgb("#F0F1F5")
    };
}

public partial class SupportTicketsPage : ContentPage
{
    private readonly ApiClient _api;

    public SupportTicketsPage(ApiClient api)
    {
        InitializeComponent();
        _api = api;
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
            var tickets = await _api.GetSupportTicketsAsync();
            bool canManage = _api.Session.Role == UserRole.Admin;
            List.ItemsSource = tickets.Select(t => new SupportTicketRowItem(t, canManage)).ToList();
        }
        catch (ApiException ex)
        {
            await DisplayAlert("Error", ex.Message, "OK");
        }
    }

    private async void OnAddClicked(object? sender, TappedEventArgs e)
    {
        var page = new SupportTicketEditPage(_api);
        page.Saved += async (_, _) => await LoadAsync();
        await Navigation.PushModalAsync(page);
    }

    private async void OnManageClicked(object? sender, EventArgs e)
    {
        if ((sender as Button)?.CommandParameter is not SupportTicketRowItem item) return;
        var page = new SupportTicketEditPage(_api, item.Dto);
        page.Saved += async (_, _) => await LoadAsync();
        await Navigation.PushModalAsync(page);
    }
}
