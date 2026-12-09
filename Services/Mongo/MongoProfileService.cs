using MongoDB.Driver;
using Koinu.Models;
using Koinu.Services;
using Koinu.Services.Contracts;
using Koinu.Services.Mongo;

namespace Koinu.Services.Repositories;

public class MongoProfileService : IProfileService
{
    private readonly MongoDbContext _db;
    private readonly IUserService _userService;
    private readonly AppState _appState;

    public MongoProfileService(MongoDbContext db, IUserService userService, AppState appState)
    {
        _db = db;
        _userService = userService;
        _appState = appState;
    }

    public async Task<ServiceResult> UpdateProfileAsync(ProfileInput input)
    {
        var user = await _userService.GetCurrentUserAsync();
        if (user is null || !_db.IsConnected) return ServiceResult.Fail("Not logged in.");

        if (string.IsNullOrWhiteSpace(input.FullName) || input.FullName.Trim().Length > ValidationRules.MaxFullNameLength)
            return ServiceResult.Fail($"Full name must be 1 to {ValidationRules.MaxFullNameLength} characters.");

        if (!ValidationRules.IsValidEmail(input.Email))
            return ServiceResult.Fail("Please enter a valid email address (max 100 characters).");

        var allowanceCheck = ValidationRules.ValidateAllowance(input.DailyAllowance);
        if (!allowanceCheck.Success) return allowanceCheck;

        var normalizedEmail = input.Email.Trim().ToLowerInvariant();
        var emailTaken = await _db.Users
            .Find(u => u.Email == normalizedEmail && u.Id != user.Id)
            .AnyAsync();
        if (emailTaken) return ServiceResult.Fail("Email is already in use.");

        var update = Builders<UserProfile>.Update
            .Set(u => u.FullName, input.FullName.Trim())
            .Set(u => u.Email, normalizedEmail)
            .Set(u => u.DailyAllowance, ValidationRules.RoundMoney(input.DailyAllowance));

        await _db.Users.UpdateOneAsync(u => u.Id == user.Id, update);
        await _appState.RefreshAsync();
        return ServiceResult.Ok();
    }

    public async Task<ServiceResult> SetAutoSaveAsync(bool enabled, string? goalId)
    {
        var user = await _userService.GetCurrentUserAsync();
        if (user is null || !_db.IsConnected) return ServiceResult.Fail("Not logged in.");

        if (enabled)
        {
            if (string.IsNullOrEmpty(goalId))
                return ServiceResult.Fail("Choose a goal for Auto-Save.");

            var goal = await _db.Goals.Find(g => g.Id == goalId && g.UserId == user.Id).FirstOrDefaultAsync();
            if (goal is null)
                return ServiceResult.Fail("Selected Auto-Save goal was not found.");

            if (goal.Saved >= goal.Target)
                return ServiceResult.Fail($"\"{goal.Name}\" has already reached 100%. Pick another goal or raise its target.");
        }

        var update = Builders<UserProfile>.Update
            .Set(u => u.AutoSaveEnabled, enabled)
            .Set(u => u.AutoSaveGoalId, enabled ? goalId : null);

        await _db.Users.UpdateOneAsync(u => u.Id == user.Id, update);
        await _appState.RefreshAsync();
        return ServiceResult.Ok();
    }

    public async Task<ServiceResult> ChangePasswordAsync(string currentPassword, string newPassword)
    {
        var user = await _userService.GetCurrentUserAsync();
        if (user is null || !_db.IsConnected) return ServiceResult.Fail("Not logged in.");

        // Accounts made with Google have no password yet, and BCrypt.Verify throws on an empty hash.
        if (string.IsNullOrEmpty(user.PasswordHash))
            return ServiceResult.Fail("This account signs in with Google, so it has no password to change.");

        if (!BCrypt.Net.BCrypt.Verify(currentPassword, user.PasswordHash))
            return ServiceResult.Fail("Current password is incorrect.");

        var newHash = BCrypt.Net.BCrypt.HashPassword(newPassword, workFactor: 11);
        var update = Builders<UserProfile>.Update.Set(u => u.PasswordHash, newHash);
        await _db.Users.UpdateOneAsync(u => u.Id == user.Id, update);

        return ServiceResult.Ok();
    }
}