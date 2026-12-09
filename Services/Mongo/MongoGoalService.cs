using MongoDB.Driver;
using Koinu.Models;
using Koinu.Services.Contracts;
using Koinu.Services.Mongo;

namespace Koinu.Services.Repositories;

public class MongoGoalService : IGoalService
{
    private readonly MongoDbContext _db;
    private readonly IUserService _userService;
    private readonly IBudgetService _budgetService;

    public MongoGoalService(MongoDbContext db, IUserService userService, IBudgetService budgetService)
    {
        _db = db;
        _userService = userService;
        _budgetService = budgetService;
    }

    public async Task<List<Goal>> GetAllAsync()
    {
        var user = await _userService.GetCurrentUserAsync();
        if (user is null || !_db.IsConnected) return [];
        return await _db.Goals.Find(g => g.UserId == user.Id).ToListAsync();
    }

    public async Task<Goal?> GetAsync(string id)
    {
        var user = await _userService.GetCurrentUserAsync();
        if (user is null || !_db.IsConnected) return null;
        return await _db.Goals.Find(g => g.Id == id && g.UserId == user.Id).FirstOrDefaultAsync();
    }

    public async Task<ServiceResult<Goal>> CreateAsync(GoalInput input)
    {
        var user = await _userService.GetCurrentUserAsync();
        if (user is null || !_db.IsConnected) return ServiceResult<Goal>.Fail("Not logged in.");

        var check = ValidationRules.ValidateGoalInput(input);
        if (!check.Success) return ServiceResult<Goal>.Fail(check.Error!);

        var goalCount = await _db.Goals.CountDocumentsAsync(g => g.UserId == user.Id);
        if (goalCount >= ValidationRules.MaxGoalsPerUser)
            return ServiceResult<Goal>.Fail($"You can only have up to {ValidationRules.MaxGoalsPerUser} savings goals.");

        var goal = new Goal
        {
            UserId = user.Id,
            Name = input.Name.Trim(),
            Target = ValidationRules.RoundMoney(input.Target),
            Saved = 0,
            Icon = input.Icon,
            Color = input.Color,
            Description = input.Description?.Trim(),
            CreatedAt = DateTime.UtcNow
        };

        await _db.Goals.InsertOneAsync(goal);
        return ServiceResult<Goal>.Ok(goal);
    }

    public async Task<ServiceResult> UpdateAsync(string id, GoalInput input)
    {
        var user = await _userService.GetCurrentUserAsync();
        if (user is null || !_db.IsConnected) return ServiceResult.Fail("Not logged in.");

        var check = ValidationRules.ValidateGoalInput(input);
        if (!check.Success) return check;

        var goal = await _db.Goals.Find(g => g.Id == id && g.UserId == user.Id).FirstOrDefaultAsync();
        if (goal is null) return ServiceResult.Fail("Goal not found.");

        var newTarget = ValidationRules.RoundMoney(input.Target);
        if (newTarget < goal.Saved)
            return ServiceResult.Fail($"Target cannot be lower than the ₱{goal.Saved:N2} already saved.");

        var update = Builders<Goal>.Update
            .Set(g => g.Name, input.Name.Trim())
            .Set(g => g.Target, newTarget)
            .Set(g => g.Icon, input.Icon)
            .Set(g => g.Color, input.Color)
            .Set(g => g.Description, input.Description?.Trim());

        await _db.Goals.UpdateOneAsync(g => g.Id == id && g.UserId == user.Id, update);
        return ServiceResult.Ok();
    }

    public async Task<ServiceResult> DeleteAsync(string id)
    {
        var user = await _userService.GetCurrentUserAsync();
        if (user is null || !_db.IsConnected) return ServiceResult.Fail("Not logged in.");

        var goal = await _db.Goals.Find(g => g.Id == id && g.UserId == user.Id).FirstOrDefaultAsync();
        if (goal is null) return ServiceResult.Fail("Goal not found.");

        if (goal.Saved > 0)
            return ServiceResult.Fail($"Cannot delete \"{goal.Name}\" while it still has ₱{goal.Saved:N2} saved.");

        if (user.AutoSaveGoalId == id)
        {
            var userUpdate = Builders<UserProfile>.Update
                .Set(u => u.AutoSaveEnabled, false)
                .Set(u => u.AutoSaveGoalId, null);
            await _db.Users.UpdateOneAsync(u => u.Id == user.Id, userUpdate);
        }

        await _db.Goals.DeleteOneAsync(g => g.Id == id && g.UserId == user.Id);
        return ServiceResult.Ok();
    }

   public async Task<ServiceResult> AddMoneyAsync(string goalId, decimal amount)
    {
        var user = await _userService.GetCurrentUserAsync();
        if (user is null || !_db.IsConnected) return ServiceResult.Fail("Not logged in.");

        var rounded = ValidationRules.RoundMoney(amount);
        if (rounded < 0.01m || rounded > ValidationRules.MaxAddMoney)
            return ServiceResult.Fail($"Amount must be between ₱0.01 and ₱{ValidationRules.MaxAddMoney:N0}.");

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
            Source = SavingsSource.AddMoney,
            Amount = rounded,
            Date = DateTime.UtcNow
        });

        return ServiceResult.Ok();
    }

    public async Task<List<Transaction>> GetContributionsAsync(string goalId)
    {
        var user = await _userService.GetCurrentUserAsync();
        if (user is null || !_db.IsConnected) return [];

        var list = await _db.Transactions
            .Find(t => t.UserId == user.Id && t.GoalId == goalId && t.Type == TransactionType.Savings)
            .SortByDescending(t => t.Date)
            .ToListAsync();

        list.ForEach(t => t.Date = PhilippineTime.ToPhTime(t.Date));
        return list;
    }
}