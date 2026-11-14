using Koinu.Models;

namespace Koinu.Services.Contracts;

/// <summary>
/// Savings goals.
/// Used by: Dashboard.razor, Savings.razor, GoalDetails.razor, GoalModal, AddMoneyModal.
/// Transfer page (teammate) will add TransferAsync(goalId, amount).
/// </summary>
public interface IGoalService
{
    Task<List<Goal>> GetAllAsync();
    Task<Goal?> GetAsync(string id);
    Task<ServiceResult<Goal>> CreateAsync(GoalInput input);
    Task<ServiceResult> UpdateAsync(string id, GoalInput input);
    Task<ServiceResult> DeleteAsync(string id);

    /// <summary>"Add Money": extra money, not taken from today's allowance.</summary>
    Task<ServiceResult> AddMoneyAsync(string goalId, decimal amount);

    /// <summary>Deposits into one goal, newest first.</summary>
    Task<List<Transaction>> GetContributionsAsync(string goalId);
}
