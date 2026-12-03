using MongoDB.Driver;
using Koinu.Models;
using Koinu.Services.Contracts;
using Koinu.Services.Mongo;

namespace Koinu.Services.Repositories;

public class MongoCategoryService : ICategoryService
{
    private readonly MongoDbContext _db;
    private readonly IUserService _userService;

    public MongoCategoryService(MongoDbContext db, IUserService userService)
    {
        _db = db;
        _userService = userService;
    }

    public async Task<List<Category>> GetAllAsync()
    {
        if (!_db.IsConnected) return GetBuiltInCategories();

        var hasBuiltIns = await _db.Categories.Find(c => c.IsDefault).AnyAsync();
        if (!hasBuiltIns)
        {
            await _db.Categories.InsertManyAsync(GetBuiltInCategories());
        }

        var user = await _userService.GetCurrentUserAsync();
        var userId = user?.Id ?? string.Empty;

        var list = await _db.Categories
            .Find(c => c.IsDefault || c.UserId == userId)
            .ToListAsync();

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

        // to count all categories (default + user-created) for the current user, we need to count all default categories and all categories created by the user
        var totalCategories = await _db.Categories.CountDocumentsAsync(c => c.IsDefault || c.UserId == user.Id);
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

    private static List<Category> GetBuiltInCategories() =>
    [
        new() { Name = "Fare", Icon = "bus", Color = "lavender", IsDefault = true },
        new() { Name = "Food / Snacks", Icon = "utensils", Color = "butter", IsDefault = true },
        new() { Name = "Printing", Icon = "printer", Color = "pink", IsDefault = true },
        new() { Name = "Supplies", Icon = "pencil", Color = "mint", IsDefault = true }
    ];
}
