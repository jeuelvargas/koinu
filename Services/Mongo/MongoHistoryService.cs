using MongoDB.Driver;
using Koinu.Models;
using Koinu.Services.Contracts;
using Koinu.Services.Mongo;

namespace Koinu.Services.Repositories;

public class MongoHistoryService : IHistoryService
{
    private readonly MongoDbContext _db;
    private readonly IUserService _userService;

    public MongoHistoryService(MongoDbContext db, IUserService userService)
    {
        _db = db;
        _userService = userService;
    }

    public async Task<List<Transaction>> GetRangeAsync(DateTime from, DateTime to)
    {
        var user = await _userService.GetCurrentUserAsync();
        if (user is null || !_db.IsConnected) return [];

        var (startUtc, endUtc) = PhilippineTime.GetUtcRangeForPhDates(from, to);

        var list = await _db.Transactions
            .Find(t => t.UserId == user.Id && t.Date >= startUtc && t.Date <= endUtc)
            .SortByDescending(t => t.Date)
            .ToListAsync();

            list.ForEach(t => t.Date = PhilippineTime.ToPhTime(t.Date));
            return list;
    }
}