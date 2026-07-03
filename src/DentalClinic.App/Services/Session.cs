using DentalClinic.Shared;

namespace DentalClinic.App.Services;

/// <summary>Logged-in user state for the running app.</summary>
public class Session
{
    public string? Token { get; set; }
    public int UserId { get; set; }
    public string FullName { get; set; } = "";
    public UserRole Role { get; set; }

    public bool IsLoggedIn => !string.IsNullOrEmpty(Token);
    public bool CanEditTreatments => Role is UserRole.Admin or UserRole.Dentist or UserRole.Hygienist;
    public bool CanManageStaff => Role is UserRole.Admin;
    public bool CanManageBilling => Role is UserRole.Admin or UserRole.Dentist or UserRole.Receptionist;
    public bool CanAdjustStock => Role is UserRole.Admin or UserRole.Dentist or UserRole.Hygienist;
    public bool CanViewReports => Role is UserRole.Admin or UserRole.Dentist;

    public void Clear()
    {
        Token = null;
        UserId = 0;
        FullName = "";
        Role = UserRole.Receptionist;
    }
}
