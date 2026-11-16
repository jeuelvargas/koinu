using Koinu.Models;

namespace Koinu.Services.Repositories;

public interface ITransactionRepository
{
    Task<IReadOnlyList<Transaction>> GetRangeAsync(
        string userId, DateTime from, DateTime to,
        CancellationToken cancellationToken = default);

    Task<Transaction?> GetAsync(
        string userId, string transactionId,
        CancellationToken cancellationToken = default);

    Task AddAsync(
        string userId, Transaction transaction,
        CancellationToken cancellationToken = default);

    Task UpdateAsync(
        string userId, Transaction transaction,
        CancellationToken cancellationToken = default);

    Task DeleteAsync(
        string userId, string transactionId,
        CancellationToken cancellationToken = default);
}