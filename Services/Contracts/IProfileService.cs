using Koinu.Models;

namespace Koinu.Services.Contracts;

/// <summary>
/// Settings / Profile: edit profile, Auto-Save, change password.
/// Used by: Settings.razor, Transfer.razor (Auto-Save card).
/// </summary>
public interface IProfileService
{
    /// <summary>Name, email and default daily allowance.</summary>
    Task<ServiceResult> UpdateProfileAsync(ProfileInput input);

    /// <summary>Turns nightly Auto-Save on/off and picks the goal it saves into.</summary>
    Task<ServiceResult> SetAutoSaveAsync(bool enabled, string? goalId);

    /// <summary>BACKEND TEAM: check the current password, then save the new one hashed.</summary>
    Task<ServiceResult> ChangePasswordAsync(string currentPassword, string newPassword);
}
