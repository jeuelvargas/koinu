using Koinu.Models;

namespace Koinu.Services.Repositories;

public interface IGoalRepository
{
    Task<IReadOnlyList<Goal>> GetAllAsync(
        string userId, CancellationToken cancellationToken = default);

    Task<Goal?> GetAsync(
        string userId, string goalId,
        CancellationToken cancellationToken = default);

    Task AddAsync(
        string userId, Goal goal,
        CancellationToken cancellationToken = default);

    Task UpdateAsync(
        string userId, Goal goal,
        CancellationToken cancellationToken = default);

    Task DeleteAsync(
        string userId, string goalId,
        CancellationToken cancellationToken = default);
}