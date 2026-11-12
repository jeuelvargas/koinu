using Koinu.Models;

namespace Koinu.Services.Contracts;

/// <summary>
/// The 4 built-in categories + the student's own categories.
/// Used by: CategoryPicker, ExpenseModal, CategoryModal, Expenses.razor.
/// </summary>
public interface ICategoryService
{
    /// <summary>Built-in categories first, then custom ones.</summary>
    Task<List<Category>> GetAllAsync();

    Task<ServiceResult<Category>> CreateAsync(string name, string icon, string color);
}
