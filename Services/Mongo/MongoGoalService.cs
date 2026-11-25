using MongoDB.Driver;
using Koinu.Models;
using Koinu.Services.Contracts;
using Koinu.Services.Mongo;

namespace Koinu.Services.Repositories;

public class MongoGoalService : IGoalService
{
    private readonly MongoDbContext _db;
    private readonly IUserService _userService;

    public MongoGoalService(MongoDbContext db, IUserService userService)
    {
        _db = db;
        _userService = userService;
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

        var goal = new Goal
        {
            UserId = user.Id,
            Name = input.Name.Trim(),
            Target = input.Target,
            Saved = 0,
            Icon = input.Icon,
            Color = input.Color,
            Description = input.Description,
            CreatedAt = DateTime.UtcNow
        };

        await _db.Goals.InsertOneAsync(goal);
        return ServiceResult<Goal>.Ok(goal);
    }

    public async Task<ServiceResult> UpdateAsync(string id, GoalInput input)
    {
        var user = await _userService.GetCurrentUserAsync();
        if (user is null || !_db.IsConnected) return ServiceResult.Fail("Not logged in.");

        var update = Builders<Goal>.Update
            .Set(g => g.Name, input.Name.Trim())
            .Set(g => g.Target, input.Target)
            .Set(g => g.Icon, input.Icon)
            .Set(g => g.Color, input.Color)
            .Set(g => g.Description, input.Description);

        await _db.Goals.UpdateOneAsync(g => g.Id == id && g.UserId == user.Id, update);
        return ServiceResult.Ok();
    }

    public async Task<ServiceResult> DeleteAsync(string id)
    {
        var user = await _userService.GetCurrentUserAsync();
        if (user is null || !_db.IsConnected) return ServiceResult.Fail("Not logged in.");

        await _db.Goals.DeleteOneAsync(g => g.Id == id && g.UserId == user.Id);
        return ServiceResult.Ok();
    }

    public async Task<ServiceResult> AddMoneyAsync(string goalId, decimal amount)
    {
        var user = await _userService.GetCurrentUserAsync();
        if (user is null || !_db.IsConnected) return ServiceResult.Fail("Not logged in.");
        if (amount <= 0) return ServiceResult.Fail("Amount must be greater than ₱0.");

        var goal = await _db.Goals.Find(g => g.Id == goalId && g.UserId == user.Id).FirstOrDefaultAsync();
        if (goal is null) return ServiceResult.Fail("Goal not found.");

        var update = Builders<Goal>.Update.Inc(g => g.Saved, amount);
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
            Amount = amount,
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