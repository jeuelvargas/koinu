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

    /// <summary>Changes a category's name, icon and color, and updates past expenses in it.</summary>
    Task<ServiceResult<Category>> UpdateAsync(string id, string name, string icon, string color);

    /// <summary>Deletes a category. Old expenses stay. Fails if only 3 categories are left.</summary>
    Task<ServiceResult> DeleteAsync(string id);
}
