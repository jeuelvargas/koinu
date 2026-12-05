using Microsoft.AspNetCore.Components.Server.ProtectedBrowserStorage;
using MongoDB.Driver;
using Koinu.Models;
using Koinu.Services;
using Koinu.Services.Contracts;
using Koinu.Services.Mongo;

namespace Koinu.Services.Repositories;

public class MongoAuthService : IAuthService
{
    private readonly MongoDbContext _db;
    private readonly UserSession _session;
    private readonly AppState _appState;
    private readonly ProtectedLocalStorage _localStorage;
    private readonly ProtectedSessionStorage _sessionStorage;

    public MongoAuthService(
        MongoDbContext db,
        UserSession session,
        AppState appState,
        ProtectedLocalStorage localStorage,
        ProtectedSessionStorage sessionStorage)
    {
        _db = db;
        _session = session;
        _appState = appState;
        _localStorage = localStorage;
        _sessionStorage = sessionStorage;
    }

    public async Task<ServiceResult> RegisterAsync(RegisterRequest request)
    {
        if (!_db.IsConnected) return ServiceResult.Fail("Database is not connected yet.");

        if (string.IsNullOrWhiteSpace(request.FullName) || request.FullName.Trim().Length > ValidationRules.MaxFullNameLength)
            return ServiceResult.Fail($"Full name must be 1 to {ValidationRules.MaxFullNameLength} characters.");

        if (!ValidationRules.IsValidEmail(request.Email))
            return ServiceResult.Fail("Please enter a valid email address (max 100 characters).");

        var allowanceCheck = ValidationRules.ValidateAllowance(request.DailyAllowance);
        if (!allowanceCheck.Success) return allowanceCheck;

        var email = request.Email.Trim().ToLowerInvariant();
        var exists = await _db.Users.Find(u => u.Email == email).AnyAsync();
        if (exists) return ServiceResult.Fail("Email is already registered.");

        var user = new UserProfile
        {
            FullName = request.FullName.Trim(),
            Email = email,
            DailyAllowance = ValidationRules.RoundMoney(request.DailyAllowance),
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password, workFactor: 11)
        };

        await _db.Users.InsertOneAsync(user);

        _session.UserId = user.Id;
        await _localStorage.SetAsync("koinu_user_id", user.Id);
        await _appState.RefreshAsync();

        return ServiceResult.Ok();
    }

    public async Task<ServiceResult> LoginAsync(string email, string password, bool rememberMe)
    {
        if (!_db.IsConnected) return ServiceResult.Fail("Database is not connected yet.");

        var normalizedEmail = email.Trim().ToLowerInvariant();
        var user = await _db.Users.Find(u => u.Email == normalizedEmail).FirstOrDefaultAsync();
        if (user is null) return ServiceResult.Fail("Invalid email or password.");

        if (user.LockoutEndUtc.HasValue && user.LockoutEndUtc.Value > DateTime.UtcNow)
        {
            var mins = Math.Ceiling((user.LockoutEndUtc.Value - DateTime.UtcNow).TotalMinutes);
            return ServiceResult.Fail($"Account locked. Try again in {mins} minute(s).");
        }

        // Accounts made with Google have no password (they always sign in with Google).
        // BCrypt.Verify throws an error on an empty hash, so stop here with a clear message.
        if (string.IsNullOrEmpty(user.PasswordHash))
            return ServiceResult.Fail("This account signs in with Google. Use the Continue with Google button.");

        if (!BCrypt.Net.BCrypt.Verify(password, user.PasswordHash))
        {
            var attempts = user.FailedLoginAttempts + 1;
            var update = Builders<UserProfile>.Update
                .Set(u => u.FailedLoginAttempts, attempts)
                .Set(u => u.LockoutEndUtc, attempts >= 5 ? DateTime.UtcNow.AddMinutes(15) : null);

            await _db.Users.UpdateOneAsync(u => u.Id == user.Id, update);
            return ServiceResult.Fail("Invalid email or password.");
        }

        var resetUpdate = Builders<UserProfile>.Update
            .Set(u => u.FailedLoginAttempts, 0)
            .Set(u => u.LockoutEndUtc, null);
        await _db.Users.UpdateOneAsync(u => u.Id == user.Id, resetUpdate);

        _session.UserId = user.Id;
        if (rememberMe)
        {
            await _localStorage.SetAsync("koinu_user_id", user.Id);
            await _sessionStorage.DeleteAsync("koinu_user_id");
        }
        else
        {
            await _sessionStorage.SetAsync("koinu_user_id", user.Id);
            await _localStorage.DeleteAsync("koinu_user_id");
        }

        await _appState.RefreshAsync();
        return ServiceResult.Ok();
    }

    public async Task LogoutAsync()
    {
        _session.UserId = null;
        await _localStorage.DeleteAsync("koinu_user_id");
        await _sessionStorage.DeleteAsync("koinu_user_id");
        await _appState.RefreshAsync();
    }

    public async Task SendPasswordResetAsync(string email)
    {
        if (!_db.IsConnected) return;
        var normalizedEmail = email.Trim().ToLowerInvariant();
        var user = await _db.Users.Find(u => u.Email == normalizedEmail).FirstOrDefaultAsync();
        if (user is null) return;
    }
}