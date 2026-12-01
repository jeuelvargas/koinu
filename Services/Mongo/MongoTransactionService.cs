using MongoDB.Driver;
using Koinu.Models;
using Koinu.Services.Contracts;
using Koinu.Services.Mongo;

namespace Koinu.Services.Repositories;

public class MongoTransactionService : ITransactionService
{
    private readonly MongoDbContext _db;
    private readonly IUserService _userService;

    public MongoTransactionService(MongoDbContext db, IUserService userService)
    {
        _db = db;
        _userService = userService;
    }

    public async Task<List<Transaction>> GetTodayExpensesAsync()
    {
        var user = await _userService.GetCurrentUserAsync();
        if (user is null || !_db.IsConnected) return [];

        var (startUtc, endUtc) = PhilippineTime.GetTodayUtcRange();
        var list = await _db.Transactions
            .Find(t => t.UserId == user.Id && t.Type == TransactionType.Expense
                    && t.Date >= startUtc && t.Date <= endUtc)
            .SortByDescending(t => t.Date)
            .ToListAsync();

        list.ForEach(t => t.Date = PhilippineTime.ToPhTime(t.Date));
        return list;
    }

    public async Task<List<Transaction>> GetRecentAsync(int count = 10)
    {
        var user = await _userService.GetCurrentUserAsync();
        if (user is null || !_db.IsConnected) return [];

        var list = await _db.Transactions
            .Find(t => t.UserId == user.Id)
            .SortByDescending(t => t.Date)
            .Limit(count)
            .ToListAsync();

        list.ForEach(t => t.Date = PhilippineTime.ToPhTime(t.Date));
        return list;
    }

    public async Task<ServiceResult> AddExpenseAsync(ExpenseInput input)
    {
        var user = await _userService.GetCurrentUserAsync();
        if (user is null || !_db.IsConnected) return ServiceResult.Fail("Not logged in.");

        var amount = ValidationRules.RoundMoney(input.Amount);
        if (amount < ValidationRules.MinExpense || amount > ValidationRules.MaxExpense)
            return ServiceResult.Fail($"Expense must be between ₱{ValidationRules.MinExpense:N2} and ₱{ValidationRules.MaxExpense:N0}.");

        if (!string.IsNullOrEmpty(input.Note) && input.Note.Trim().Length > ValidationRules.MaxNoteLength)
            return ServiceResult.Fail($"Note must be {ValidationRules.MaxNoteLength} characters or fewer.");

        var category = await _db.Categories.Find(c => c.Id == input.CategoryId).FirstOrDefaultAsync();

        var tx = new Transaction
        {
            UserId = user.Id,
            Type = TransactionType.Expense,
            Amount = amount,
            CategoryId = input.CategoryId,
            CategoryName = category?.Name ?? "Other",
            Icon = category?.Icon ?? "tag",
            Color = category?.Color ?? "lavender",
            Note = input.Note?.Trim(),
            Date = DateTime.UtcNow
        };

        await _db.Transactions.InsertOneAsync(tx);
        return ServiceResult.Ok();
    }

    public async Task<ServiceResult> UpdateExpenseAsync(string id, ExpenseInput input)
    {
        var user = await _userService.GetCurrentUserAsync();
        if (user is null || !_db.IsConnected) return ServiceResult.Fail("Not logged in.");

        var amount = ValidationRules.RoundMoney(input.Amount);
        if (amount < ValidationRules.MinExpense || amount > ValidationRules.MaxExpense)
            return ServiceResult.Fail($"Expense must be between ₱{ValidationRules.MinExpense:N2} and ₱{ValidationRules.MaxExpense:N0}.");

        if (!string.IsNullOrEmpty(input.Note) && input.Note.Trim().Length > ValidationRules.MaxNoteLength)
            return ServiceResult.Fail($"Note must be {ValidationRules.MaxNoteLength} characters or fewer.");

        var category = await _db.Categories.Find(c => c.Id == input.CategoryId).FirstOrDefaultAsync();

        var update = Builders<Transaction>.Update
            .Set(t => t.Amount, amount)
            .Set(t => t.CategoryId, input.CategoryId)
            .Set(t => t.CategoryName, category?.Name ?? "Other")
            .Set(t => t.Icon, category?.Icon ?? "tag")
            .Set(t => t.Color, category?.Color ?? "lavender")
            .Set(t => t.Note, input.Note?.Trim());

        await _db.Transactions.UpdateOneAsync(t => t.Id == id && t.UserId == user.Id, update);
        return ServiceResult.Ok();
    }

    public async Task<ServiceResult> DeleteAsync(string id)
    {
        var user = await _userService.GetCurrentUserAsync();
        if (user is null || !_db.IsConnected) return ServiceResult.Fail("Not logged in.");

        var tx = await _db.Transactions.Find(t => t.Id == id && t.UserId == user.Id).FirstOrDefaultAsync();
        if (tx is null) return ServiceResult.Fail("Transaction not found.");

        if (tx.Type == TransactionType.Savings && !string.IsNullOrEmpty(tx.GoalId))
        {
            var goalUpdate = Builders<Goal>.Update.Inc(g => g.Saved, -tx.Amount);
            await _db.Goals.UpdateOneAsync(g => g.Id == tx.GoalId && g.UserId == user.Id, goalUpdate);
        }

        await _db.Transactions.DeleteOneAsync(t => t.Id == id && t.UserId == user.Id);
        return ServiceResult.Ok();
    }
}