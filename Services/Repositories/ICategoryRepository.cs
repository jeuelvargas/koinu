using Koinu.Models;

namespace Koinu.Services.Repositories;

public interface IUserRepository
{
    Task<AccountRecord?> GetAccountByEmailAsync(
        string normalizedEmail,
        CancellationToken cancellationToken = default);

    Task<UserProfile?> GetProfileAsync(
        string userId,
        CancellationToken cancellationToken = default);

    // Returns false if that email is already registered.
    Task<bool> TryCreateAsync(
        AccountRecord account,
        UserProfile profile,
        CancellationToken cancellationToken = default);

    // Updates the profile and account email together.
    // Returns false if the new email is already in use.
    Task<bool> TryUpdateProfileAsync(
        string userId,
        UserProfile profile,
        string normalizedEmail,
        CancellationToken cancellationToken = default);

    Task UpdatePasswordHashAsync(
        string userId,
        string passwordHash,
        CancellationToken cancellationToken = default);
}
