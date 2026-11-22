using MongoDB.Driver;
using Koinu.Models;
using Koinu.Services.Contracts;
using Koinu.Services.Mongo;

namespace Koinu.Services.Repositories;

public class MongoBudgetService : IBudgetService
{
    private readonly MongoDbContext _db;
    private readonly IUserService _userService;

    public MongoBudgetService(MongoDbContext db, IUserService userService)
    {
        _db = db;
        _userService = userService;
    }

    public async Task<DaySummary> GetTodaySummaryAsync()
    {
        var user = await _userService.GetCurrentUserAsync();
        if (user is null || !_db.IsConnected) return new DaySummary(0, 0, 0);

        var (startUtc, endUtc) = PhilippineTime.GetTodayUtcRange();
        var todayTx = await _db.Transactions
            .Find(t => t.UserId == user.Id && t.Date >= startUtc && t.Date <= endUtc)
            .ToListAsync();

        var spent = todayTx
            .Where(t => t.Type == TransactionType.Expense)
            .Sum(t => t.Amount);

        // Transfer & AutoSave reduce today's allowance; AddMoney does NOT
        var transferred = todayTx
            .Where(t => t.Type == TransactionType.Savings && t.Source != SavingsSource.AddMoney)
            .Sum(t => t.Amount);

        return new DaySummary(user.DailyAllowance, spent, transferred);
    }
}