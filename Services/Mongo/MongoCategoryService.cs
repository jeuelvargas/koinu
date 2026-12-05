using MongoDB.Driver;
using Koinu.Models;
using Koinu.Services.Contracts;
using Koinu.Services.Mongo;

namespace Koinu.Services.Repositories;

public class MongoCategoryService : ICategoryService
{
    private readonly MongoDbContext _db;
    private readonly IUserService _userService;

    // Stops two pages from giving the same student their starter categories twice at the same moment.
    private static readonly SemaphoreSlim _setupLock = new(1, 1);

    public MongoCategoryService(MongoDbContext db, IUserService userService)
    {
        _db = db;
        _userService = userService;
    }

    public async Task<List<Category>> GetAllAsync()
    {
        if (!_db.IsConnected) return GetBuiltInCategories();

        var user = await _userService.GetCurrentUserAsync();
        if (user is null) return GetBuiltInCategories();

        await EnsureOwnStarterCategoriesAsync(user.Id);

        // Every category now belongs to the student, including their copies of the 4 built-ins.
        var list = await _db.Categories.Find(c => c.UserId == user.Id).ToListAsync();

        return list
            .OrderByDescending(c => c.IsDefault)
            .ThenBy(c => c.Name)
            .ToList();
    }

    public async Task<ServiceResult<Category>> CreateAsync(string name, string icon, string color)
    {
        var user = await _userService.GetCurrentUserAsync();
        if (user is null || !_db.IsConnected)
            return ServiceResult<Category>.Fail("Not logged in.");

        if (string.IsNullOrWhiteSpace(name) || name.Trim().Length > ValidationRules.MaxCategoryNameLength)
            return ServiceResult<Category>.Fail($"Category name must be 1 to {ValidationRules.MaxCategoryNameLength} characters.");

        await EnsureOwnStarterCategoriesAsync(user.Id);

        // Count all of this student's categories (their 4 starter copies + the ones they made).
        var totalCategories = await _db.Categories.CountDocumentsAsync(c => c.UserId == user.Id);
        if (totalCategories >= ValidationRules.MaxCustomCategoriesPerUser)
            return ServiceResult<Category>.Fail($"You can only have up to {ValidationRules.MaxCustomCategoriesPerUser} categories.");

        var category = new Category
        {
            UserId = user.Id,
            Name = name.Trim(),
            Icon = icon,
            Color = color,
            IsDefault = false
        };

        await _db.Categories.InsertOneAsync(category);
        return ServiceResult<Category>.Ok(category);
    }

    public async Task<ServiceResult<Category>> UpdateAsync(string id, string name, string icon, string color)
    {
        var user = await _userService.GetCurrentUserAsync();
        if (user is null || !_db.IsConnected)
            return ServiceResult<Category>.Fail("Not logged in.");

        if (string.IsNullOrWhiteSpace(name) || name.Trim().Length > ValidationRules.MaxCategoryNameLength)
            return ServiceResult<Category>.Fail($"Category name must be 1 to {ValidationRules.MaxCategoryNameLength} characters.");

        // Only the student's own categories can be changed.
        var category = await _db.Categories.Find(c => c.Id == id && c.UserId == user.Id).FirstOrDefaultAsync();
        if (category is null)
            return ServiceResult<Category>.Fail("Category not found.");

        category.Name = name.Trim();
        category.Icon = icon;
        category.Color = color;
        await _db.Categories.ReplaceOneAsync(c => c.Id == id && c.UserId == user.Id, category);

        // Rename the student's old expenses in this category too, so History shows the new name.
        var update = Builders<Transaction>.Update
            .Set(t => t.CategoryName, category.Name)
            .Set(t => t.Icon, category.Icon)
            .Set(t => t.Color, category.Color);
        await _db.Transactions.UpdateManyAsync(t => t.UserId == user.Id && t.CategoryId == id, update);

        return ServiceResult<Category>.Ok(category);
    }

    public async Task<ServiceResult> DeleteAsync(string id)
    {
        var user = await _userService.GetCurrentUserAsync();
        if (user is null || !_db.IsConnected)
            return ServiceResult.Fail("Not logged in.");

        var total = await _db.Categories.CountDocumentsAsync(c => c.UserId == user.Id);
        if (total <= ValidationRules.MinCategoriesPerUser)
            return ServiceResult.Fail($"Keep at least {ValidationRules.MinCategoriesPerUser} categories.");

        // Only the category is deleted. Old expenses keep their own copy of its name, icon and color.
        var result = await _db.Categories.DeleteOneAsync(c => c.Id == id && c.UserId == user.Id);
        if (result.DeletedCount != 1) return ServiceResult.Fail("Category not found.");

        // Favorites in this category can't be used anymore, so they go too.
        await _db.Favorites.DeleteManyAsync(f => f.UserId == user.Id && f.CategoryId == id);
        return ServiceResult.Ok();
    }

    /// <summary>
    /// The 4 built-in categories used to be shared by everyone, so editing one would change it for every student.
    /// Now each student gets their own copy the first time. Their old expenses are moved to the copies.
    /// </summary>
    private async Task EnsureOwnStarterCategoriesAsync(string userId)
    {
        if (await _db.Categories.Find(c => c.UserId == userId && c.IsDefault).AnyAsync()) return;

        await _setupLock.WaitAsync();
        try
        {
            // Check again: another page may have just done it.
            if (await _db.Categories.Find(c => c.UserId == userId && c.IsDefault).AnyAsync()) return;

            // The shared originals (UserId is empty). Create them once if the database is brand new.
            var shared = await _db.Categories.Find(c => c.IsDefault && c.UserId == "").ToListAsync();
            if (shared.Count == 0)
            {
                shared = GetBuiltInCategories();
                await _db.Categories.InsertManyAsync(shared);
            }

            foreach (var original in shared)
            {
                var copy = new Category
                {
                    UserId = userId,
                    Name = original.Name,
                    Icon = original.Icon,
                    Color = original.Color,
                    IsDefault = true
                };
                await _db.Categories.InsertOneAsync(copy);

                // Point this student's old expenses at their own copy.
                await _db.Transactions.UpdateManyAsync(
                    t => t.UserId == userId && t.CategoryId == original.Id,
                    Builders<Transaction>.Update.Set(t => t.CategoryId, copy.Id));
            }
        }
        finally
        {
            _setupLock.Release();
        }
    }

    private static List<Category> GetBuiltInCategories() =>
    [
        new() { Name = "Fare", Icon = "bus", Color = "lavender", IsDefault = true },
        new() { Name = "Food / Snacks", Icon = "utensils", Color = "butter", IsDefault = true },
        new() { Name = "Printing", Icon = "printer", Color = "pink", IsDefault = true },
        new() { Name = "Supplies", Icon = "pencil", Color = "mint", IsDefault = true }
    ];
}
