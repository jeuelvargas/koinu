using MongoDB.Driver;
using Koinu.Models;
using Koinu.Services.Contracts;
using Koinu.Services.Mongo;

namespace Koinu.Services.Repositories;

public class MongoSavingsTransferService : ISavingsTransferService
{
    private readonly MongoDbContext _db;
    private readonly IUserService _userService;
    private readonly IBudgetService _budgetService;

    public MongoSavingsTransferService(MongoDbContext db, IUserService userService, IBudgetService budgetService)
    {
        _db = db;
        _userService = userService;
        _budgetService = budgetService;
    }

    public async Task<ServiceResult> TransferAsync(string goalId, decimal amount)
    {
        var user = await _userService.GetCurrentUserAsync();
        if (user is null || !_db.IsConnected) return ServiceResult.Fail("Not logged in.");

        var rounded = ValidationRules.RoundMoney(amount);
        if (rounded < 0.01m) return ServiceResult.Fail("Amount must be at least ₱0.01.");

        var summary = await _budgetService.GetTodaySummaryAsync();
        if (summary.Overspent || rounded > summary.Remaining)
            return ServiceResult.Fail("Insufficient remaining allowance for today.");

        var goal = await _db.Goals.Find(g => g.Id == goalId && g.UserId == user.Id).FirstOrDefaultAsync();
        if (goal is null) return ServiceResult.Fail("Goal not found.");

        var needed = ValidationRules.RoundMoney(goal.Target - goal.Saved);
        if (needed <= 0m)
            return ServiceResult.Fail($"\"{goal.Name}\" has already reached its target quota.");

        if (rounded > needed)
            return ServiceResult.Fail($"You only need ₱{needed:N2} more to reach this goal's target.");

        var update = Builders<Goal>.Update.Inc(g => g.Saved, rounded);
        await _db.Goals.UpdateOneAsync(g => g.Id == goalId && g.UserId == user.Id, update);

        await _db.Transactions.InsertOneAsync(new Transaction
        {
            UserId = user.Id,
            Type = TransactionType.Savings,
            GoalId = goal.Id,
            GoalName = goal.Name,
            Icon = goal.Icon,
            Color = goal.Color,
            Source = SavingsSource.Transfer,
            Amount = rounded,
            Date = DateTime.UtcNow
        });

        return ServiceResult.Ok();
    }
}