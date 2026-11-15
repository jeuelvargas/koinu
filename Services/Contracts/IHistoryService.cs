using Koinu.Models;

namespace Koinu.Services.Contracts;

/// <summary>
/// Transaction History: expenses and savings between two dates.
/// Used by: History.razor, Transfer.razor ("Today's transfers").
/// </summary>
public interface IHistoryService
{
    /// <summary>All transactions from the start of <paramref name="from"/> to the end of <paramref name="to"/>, newest first.</summary>
    Task<List<Transaction>> GetRangeAsync(DateTime from, DateTime to);
}
