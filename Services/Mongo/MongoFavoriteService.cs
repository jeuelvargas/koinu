using MongoDB.Driver;
using Koinu.Models;
using Koinu.Services.Contracts;
using Koinu.Services.Mongo;

namespace Koinu.Services.Repositories;

public class MongoFavoriteService : IFavoriteService
{
    private readonly MongoDbContext _db;
    private readonly IUserService _userService;

    public MongoFavoriteService(MongoDbContext db, IUserService userService)
    {
        _db = db;
        _userService = userService;
    }

    public async Task<List<Favorite>> GetAllAsync()
    {
        var user = await _userService.GetCurrentUserAsync();
        if (user is null || !_db.IsConnected) return [];

        return await _db.Favorites
            .Find(f => f.UserId == user.Id)
            .SortBy(f => f.CreatedAt)
            .ToListAsync();
    }

    public async Task<ServiceResult<Favorite>> AddAsync(ExpenseInput input)
    {
        var user = await _userService.GetCurrentUserAsync();
        if (user is null || !_db.IsConnected) return ServiceResult<Favorite>.Fail("Not logged in.");

        var check = await ValidateAsync(user.Id, input, exceptId: null);
        if (check is not null) return ServiceResult<Favorite>.Fail(check);
        var amount = ValidationRules.RoundMoney(input.Amount);
        var note = string.IsNullOrWhiteSpace(input.Note) ? null : input.Note.Trim();

        var count = await _db.Favorites.CountDocumentsAsync(f => f.UserId == user.Id);
        if (count >= ValidationRules.MaxFavoritesPerUser)
            return ServiceResult<Favorite>.Fail($"You can have up to {ValidationRules.MaxFavoritesPerUser} favorites. Remove one first.");

        var favorite = new Favorite
        {
            UserId = user.Id,
            CategoryId = input.CategoryId,
            Amount = amount,
            Note = note,
            CreatedAt = DateTime.UtcNow
        };

        await _db.Favorites.InsertOneAsync(favorite);
        return ServiceResult<Favorite>.Ok(favorite);
    }

    public async Task<ServiceResult> UpdateAsync(string id, ExpenseInput input)
    {
        var user = await _userService.GetCurrentUserAsync();
        if (user is null || !_db.IsConnected) return ServiceResult.Fail("Not logged in.");

        var check = await ValidateAsync(user.Id, input, exceptId: id);
        if (check is not null) return ServiceResult.Fail(check);

        var update = Builders<Favorite>.Update
            .Set(f => f.Amount, ValidationRules.RoundMoney(input.Amount))
            .Set(f => f.CategoryId, input.CategoryId)
            .Set(f => f.Note, string.IsNullOrWhiteSpace(input.Note) ? null : input.Note.Trim());

        var result = await _db.Favorites.UpdateOneAsync(f => f.Id == id && f.UserId == user.Id, update);
        return result.MatchedCount == 1 ? ServiceResult.Ok() : ServiceResult.Fail("Favorite not found.");
    }

    /// <summary>Shared checks for Add and Update. Returns an error message, or null when everything is fine.</summary>
    private async Task<string?> ValidateAsync(string userId, ExpenseInput input, string? exceptId)
    {
        // Same limits as a normal expense.
        var amount = ValidationRules.RoundMoney(input.Amount);
        if (amount < ValidationRules.MinExpense || amount > ValidationRules.MaxExpense)
            return $"Expense must be between ₱{ValidationRules.MinExpense:N2} and ₱{ValidationRules.MaxExpense:N0}.";

        if (!string.IsNullOrWhiteSpace(input.Note) && input.Note.Trim().Length > ValidationRules.MaxNoteLength)
            return $"Note must be {ValidationRules.MaxNoteLength} characters or fewer.";

        // The category must be one of the student's own.
        var hasCategory = await _db.Categories.Find(c => c.Id == input.CategoryId && c.UserId == userId).AnyAsync();
        if (!hasCategory) return "Choose a category.";

        // No duplicates: one favorite per category + amount (ignoring the one being edited).
        var exists = await _db.Favorites
            .Find(f => f.UserId == userId && f.CategoryId == input.CategoryId && f.Amount == amount && f.Id != exceptId)
            .AnyAsync();
        if (exists) return "That's already a favorite.";

        return null;
    }

    public async Task<ServiceResult> DeleteAsync(string id)
    {
        var user = await _userService.GetCurrentUserAsync();
        if (user is null || !_db.IsConnected) return ServiceResult.Fail("Not logged in.");

        var result = await _db.Favorites.DeleteOneAsync(f => f.Id == id && f.UserId == user.Id);
        return result.DeletedCount == 1 ? ServiceResult.Ok() : ServiceResult.Fail("Favorite not found.");
    }
}
