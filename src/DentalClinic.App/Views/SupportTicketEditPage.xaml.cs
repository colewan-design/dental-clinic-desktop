using DentalClinic.App.Services;
using DentalClinic.Shared;

namespace DentalClinic.App.Views;

public partial class SupportTicketEditPage : ContentPage
{
    private readonly ApiClient _api;
    private readonly SupportTicketDto? _existing;
    private List<PatientDto> _patients = [];
    private List<StaffDto> _staff = [];

    public event EventHandler? Saved;

    /// <summary>Create-mode constructor.</summary>
    public SupportTicketEditPage(ApiClient api)
    {
        InitializeComponent();
        _api = api;
        _existing = null;

        HeaderLabel.Text = "New support ticket";
        PriorityPicker.ItemsSource = Enum.GetValues<SupportTicketPriority>().Select(p => p.ToString()).ToList();
        PriorityPicker.SelectedIndex = (int)SupportTicketPriority.Medium;
    }

    /// <summary>Manage-mode constructor (status/assignee editing).</summary>
    public SupportTicketEditPage(ApiClient api, SupportTicketDto existing)
    {
        InitializeComponent();
        _api = api;
        _existing = existing;

        HeaderLabel.Text = existing.Subject;
        DescriptionLabel.Text = existing.Description;
        MetaLabel.Text = $"Raised by {existing.RaisedByName} on {existing.CreatedDate:MMM d, yyyy}"
            + (existing.PatientName is null ? "" : $" · Re: {existing.PatientName}");

        CreateSection.IsVisible = false;
        ManageSection.IsVisible = true;

        StatusPicker.ItemsSource = Enum.GetValues<SupportTicketStatus>().Select(s => s.ToString()).ToList();
        StatusPicker.SelectedIndex = (int)existing.Status;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        try
        {
            if (_existing is null)
            {
                _patients = await _api.SearchPatientsAsync();
                PatientPicker.ItemsSource = new List<string> { "(None)" }.Concat(_patients.Select(p => p.FullName)).ToList();
                PatientPicker.SelectedIndex = 0;
            }
            else
            {
                _staff = await _api.GetStaffAsync();
                AssigneePicker.ItemsSource = new List<string> { "(Unassigned)" }.Concat(_staff.Select(s => s.FullName)).ToList();
                AssigneePicker.SelectedIndex = _existing.AssignedToUserId is null ? 0
                    : _staff.FindIndex(s => s.Id == _existing.AssignedToUserId) + 1;
                if (AssigneePicker.SelectedIndex < 0) AssigneePicker.SelectedIndex = 0;
            }
        }
        catch (ApiException ex)
        {
            await DisplayAlert("Error", ex.Message, "OK");
        }
    }

    private async void OnSaveClicked(object? sender, EventArgs e)
    {
        ErrorLabel.IsVisible = false;
        try
        {
            if (_existing is null)
            {
                if (string.IsNullOrWhiteSpace(SubjectEntry.Text))
                {
                    ShowError("Subject is required.");
                    return;
                }
                await _api.CreateSupportTicketAsync(new CreateSupportTicketRequest
                {
                    Subject = SubjectEntry.Text.Trim(),
                    Description = DescriptionEditor.Text?.Trim() ?? "",
                    Priority = Enum.GetValues<SupportTicketPriority>()[PriorityPicker.SelectedIndex],
                    PatientId = PatientPicker.SelectedIndex <= 0 ? null : _patients[PatientPicker.SelectedIndex - 1].Id
                });
            }
            else
            {
                await _api.SetTicketStatusAsync(_existing.Id, new UpdateSupportTicketStatusRequest
                {
                    Status = Enum.GetValues<SupportTicketStatus>()[StatusPicker.SelectedIndex],
                    AssignedToUserId = AssigneePicker.SelectedIndex <= 0 ? null : _staff[AssigneePicker.SelectedIndex - 1].Id
                });
            }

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
