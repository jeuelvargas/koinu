using Koinu.Models;

namespace Koinu.Services.Contracts;

/// <summary>
/// The signed-in student's profile.
/// Used by: AppState (sidebar, avatar, greeting).
/// Settings page (teammate) will add UpdateProfileAsync / ChangePasswordAsync here.
/// </summary>
public interface IUserService
{
    Task<UserProfile?> GetCurrentUserAsync();
}
