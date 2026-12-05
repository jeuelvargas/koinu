using System.Collections.Concurrent;
using System.Security.Cryptography;
using MongoDB.Driver;
using Koinu.Models;

namespace Koinu.Services.Mongo;

/// <summary>
/// Runs after Google say who the person is.
/// It finds or creates their KOINU account and hands back a one-time code.
/// The code is swapped for a real login on the page (ExternalFinish.razor), so the
/// normal login storage in the browser is used and nothing else in the app changes.
/// One instance for the whole app (it keeps the codes in memory for 90 seconds).
/// </summary>
public class ExternalLoginService
{
    private static readonly TimeSpan CodeLifetime = TimeSpan.FromSeconds(90);

    private readonly MongoDbContext _db;
    private readonly ConcurrentDictionary<string, (string UserId, DateTime ExpiresUtc)> _codes = new();

    public ExternalLoginService(MongoDbContext db)
    {
        _db = db;
    }

    /// <summary>
    /// Returns a one-time code on success. On failure, Error is a short code from ExternalErrors.
    /// </summary>
    public async Task<ServiceResult<string>> SignInAsync(string provider, string? subjectId, string? email, string? name)
    {
        if (!_db.IsConnected) return ServiceResult<string>.Fail(ExternalErrors.Failed);
        if (string.IsNullOrWhiteSpace(subjectId)) return ServiceResult<string>.Fail(ExternalErrors.Failed);
        if (provider != ExternalProviders.Google)
            return ServiceResult<string>.Fail(ExternalErrors.NotSetUp);

        var normalizedEmail = (email ?? "").Trim().ToLowerInvariant();
        if (!normalizedEmail.Contains('@')) return ServiceResult<string>.Fail(ExternalErrors.NoEmail);

        // 1. Has this Google account signed in before?
        var user = await _db.Users.Find(ByProviderId(provider, subjectId)).FirstOrDefaultAsync();

        if (user is null)
        {
            // 2. Is the email already registered on KOINU?
            user = await _db.Users.Find(u => u.Email == normalizedEmail).FirstOrDefaultAsync();

            if (user is not null)
            {
                // Google confirms the email belongs to the person, so we link it to the existing account.
                await _db.Users.UpdateOneAsync(u => u.Id == user.Id, Builders<UserProfile>.Update.Set(u => u.GoogleId, subjectId));
            }
            else
            {
                // 3. New person: create the account. They can change the allowance in Settings.
                user = new UserProfile
                {
                    FullName = string.IsNullOrWhiteSpace(name) ? normalizedEmail.Split('@')[0] : name.Trim(),
                    Email = normalizedEmail,
                    DailyAllowance = 500m,
                    PasswordHash = ""
                };
                user.GoogleId = subjectId;

                try
                {
                    await _db.Users.InsertOneAsync(user);
                }
                catch (MongoWriteException ex) when (ex.WriteError.Category == ServerErrorCategory.DuplicateKey)
                {
                    Console.WriteLine($"External sign-in duplicate key: {ex.WriteError.Message}");
                    return ServiceResult<string>.Fail(ExternalErrors.Failed);
                }
            }
        }

        return ServiceResult<string>.Ok(CreateCode(user.Id));
    }

    /// <summary>Swaps a code for the user id. A code works once and only for 90 seconds.</summary>
    public string? Redeem(string? code)
    {
        if (string.IsNullOrWhiteSpace(code)) return null;
        if (!_codes.TryRemove(code.Trim(), out var entry)) return null;
        return entry.ExpiresUtc < DateTime.UtcNow ? null : entry.UserId;
    }

    private string CreateCode(string userId)
    {
        // Clear out old codes nobody used.
        foreach (var pair in _codes)
        {
            if (pair.Value.ExpiresUtc < DateTime.UtcNow) _codes.TryRemove(pair.Key, out _);
        }

        var code = Convert.ToHexString(RandomNumberGenerator.GetBytes(32)).ToLowerInvariant();
        _codes[code] = (userId, DateTime.UtcNow.Add(CodeLifetime));
        return code;
    }

    private static FilterDefinition<UserProfile> ByProviderId(string provider, string id) =>
        Builders<UserProfile>.Filter.Eq(u => u.GoogleId, id);
}
