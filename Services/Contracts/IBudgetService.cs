using Koinu.Models;

namespace Koinu.Services.Contracts;

/// <summary>
/// Today's allowance math: allowance - expenses - transfers = remaining.
/// Used by: Dashboard.razor, Expenses.razor.
/// </summary>
public interface IBudgetService
{
    Task<DaySummary> GetTodaySummaryAsync();
}
