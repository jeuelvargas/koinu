using Koinu.Models;

namespace Koinu.Services.Contracts;

/// <summary>
/// Login, Register, Logout, Forgot password.
/// Used by: Login.razor, Register.razor, MainLayout.razor (logout).
/// BACKEND TEAM: implement with real accounts + hashed passwords.
/// </summary>
public interface IAuthService
{
    Task<ServiceResult> LoginAsync(string email, string password, bool rememberMe);
    Task<ServiceResult> RegisterAsync(RegisterRequest request);
    Task LogoutAsync();
    Task SendPasswordResetAsync(string email);
}
