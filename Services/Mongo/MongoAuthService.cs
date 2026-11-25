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

    public MongoAuthService(
        MongoDbContext db,
        UserSession session,
        AppState appState,
        ProtectedLocalStorage localStorage)
    {
        _db = db;
        _session = session;
        _appState = appState;
        _localStorage = localStorage;
    }

    public async Task<ServiceResult> RegisterAsync(RegisterRequest request)
    {
        if (!_db.IsConnected) return ServiceResult.Fail("Database is not connected yet.");

        var email = request.Email.Trim().ToLowerInvariant();
        var exists = await _db.Users.Find(u => u.Email == email).AnyAsync();
        if (exists) return ServiceResult.Fail("Email is already registered.");

        var user = new UserProfile
        {
            FullName = request.FullName.Trim(),
            Email = email,
            DailyAllowance = request.DailyAllowance,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password, workFactor: 11)
        };
       // duplication of account, when email is already used
        try
        {
            await _db.Users.InsertOneAsync(user); 
        }
        catch (MongoWriteException ex) when (ex.WriteError.Category == ServerErrorCategory.DuplicateKey)
        {
            Console.WriteLine($"Register duplicate key: {ex.WriteError.Message}");
            return ServiceResult.Fail(
                ex.WriteError.Message.Contains("ux_users_email")
                    ? "Email is already registered."
                    : "Could not create the account (duplicate record). Please tell your teammates.");
        }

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
            await _localStorage.SetAsync("koinu_user_id", user.Id);
        else
            await _localStorage.DeleteAsync("koinu_user_id");

        await _appState.RefreshAsync();
        return ServiceResult.Ok();
    }

    public async Task LogoutAsync()
    {
        _session.UserId = null;
        await _localStorage.DeleteAsync("koinu_user_id");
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