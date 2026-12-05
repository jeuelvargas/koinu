using Koinu.Models;

namespace Koinu.Services.Contracts;

/// <summary>
/// Favorite expenses (the "favorites" collection).
/// Used by: Dashboard.razor (Quick expense logger).
/// </summary>
public interface IFavoriteService
{
    /// <summary>The student's favorites, oldest first (the order they were saved).</summary>
    Task<List<Favorite>> GetAllAsync();

    /// <summary>Saves the amount + category (+ description) as a favorite. Fails on duplicates or when the limit is reached.</summary>
    Task<ServiceResult<Favorite>> AddAsync(ExpenseInput input);

    /// <summary>Changes a favorite's amount, category or description (Edit favorite on Daily Expenses).</summary>
    Task<ServiceResult> UpdateAsync(string id, ExpenseInput input);

    Task<ServiceResult> DeleteAsync(string id);
}
