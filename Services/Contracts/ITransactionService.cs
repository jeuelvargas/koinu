using Koinu.Models;

namespace Koinu.Services.Contracts;

/// <summary>
/// Expenses and savings deposits (the "transactions" collection).
/// Used by: Dashboard.razor, Expenses.razor, ExpenseModal, TransactionDetailModal.
/// History page (teammate) will add a method like GetRangeAsync(from, to).
/// </summary>
public interface ITransactionService
{
    /// <summary>Today's expenses, newest first.</summary>
    Task<List<Transaction>> GetTodayExpensesAsync();

    /// <summary>Latest expenses + savings, newest first (Dashboard "Recent transactions").</summary>
    Task<List<Transaction>> GetRecentAsync(int count);

    Task<ServiceResult> AddExpenseAsync(ExpenseInput input);
    Task<ServiceResult> UpdateExpenseAsync(string id, ExpenseInput input);

    /// <summary>Deletes an expense or a savings deposit (a deposit also comes back out of its goal).</summary>
    Task<ServiceResult> DeleteAsync(string id);
}
