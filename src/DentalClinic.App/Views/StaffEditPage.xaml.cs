using DentalClinic.App.Services;
using DentalClinic.Shared;

namespace DentalClinic.App.Views;

public partial class StaffEditPage : ContentPage
{
    private readonly ApiClient _api;
    private readonly StaffDto? _existing;

    public event EventHandler? Saved;

    public StaffEditPage(ApiClient api, StaffDto? existing)
    {
        InitializeComponent();
        _api = api;
        _existing = existing;

        HeaderLabel.Text = existing is null ? "New staff member" : "Edit staff member";
        RolePicker.ItemsSource = Enum.GetValues<UserRole>().Select(r => r.ToString()).ToList();

        if (existing is not null)
        {
            UsernameEntry.Text = existing.Username;
            UsernameEntry.IsEnabled = false;
            FullNameEntry.Text = existing.FullName;
            RolePicker.SelectedIndex = (int)existing.Role;
            PasswordLabel.Text = "New password (leave blank to keep current)";
            ActiveRow.IsVisible = true;
            ActiveSwitch.IsToggled = existing.IsActive;
        }
        else
        {
            RolePicker.SelectedIndex = (int)UserRole.Receptionist;
        }
    }

    private async void OnSaveClicked(object? sender, EventArgs e)
    {
        ErrorLabel.IsVisible = false;

        if (string.IsNullOrWhiteSpace(FullNameEntry.Text))
        {
            ShowError("Full name is required.");
            return;
        }
        var role = Enum.GetValues<UserRole>()[RolePicker.SelectedIndex];

        try
        {
            if (_existing is null)
            {
                if (string.IsNullOrWhiteSpace(UsernameEntry.Text))
                {
                    ShowError("Username is required.");
                    return;
                }
                if (string.IsNullOrWhiteSpace(PasswordEntry.Text) || PasswordEntry.Text.Length < 6)
                {
                    ShowError("Password must be at least 6 characters.");
                    return;
                }
                await _api.CreateStaffAsync(new CreateStaffRequest
                {
                    Username = UsernameEntry.Text.Trim(),
                    Password = PasswordEntry.Text,
                    FullName = FullNameEntry.Text.Trim(),
                    Role = role
                });
            }
            else
            {
                await _api.UpdateStaffAsync(_existing.Id, new UpdateStaffRequest
                {
                    FullName = FullNameEntry.Text.Trim(),
                    Role = role,
                    NewPassword = string.IsNullOrWhiteSpace(PasswordEntry.Text) ? null : PasswordEntry.Text
                });
                if (ActiveSwitch.IsToggled != _existing.IsActive)
                    await _api.SetStaffActiveAsync(_existing.Id, ActiveSwitch.IsToggled);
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
