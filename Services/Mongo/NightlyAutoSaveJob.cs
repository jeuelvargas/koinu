using Microsoft.Extensions.Hosting;
using MongoDB.Driver;
using Koinu.Models;

namespace Koinu.Services.Mongo;

public class NightlyAutoSaveJob : BackgroundService
{
    private readonly MongoDbContext _db;

    public NightlyAutoSaveJob(MongoDbContext db)
    {
        _db = db;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(1));

        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            if (!_db.IsConnected) continue;

            var nowPh = PhilippineTime.Now;
            if (nowPh.Hour < 21) continue; // Wait until 9:00 PM PHT

            var todayKey = nowPh.ToString("yyyy-MM-dd");
            var (startUtc, endUtc) = PhilippineTime.GetTodayUtcRange();

            var eligibleUsers = await _db.Users
                .Find(u => u.AutoSaveEnabled
                        && !string.IsNullOrEmpty(u.AutoSaveGoalId)
                        && u.LastAutoSaveDatePh != todayKey)
                .ToListAsync(stoppingToken);

            foreach (var user in eligibleUsers)
            {
                var todayTx = await _db.Transactions
                    .Find(t => t.UserId == user.Id && t.Date >= startUtc && t.Date <= endUtc)
                    .ToListAsync(stoppingToken);

                var spent = todayTx
                    .Where(t => t.Type == TransactionType.Expense)
                    .Sum(t => t.Amount);

                var transferred = todayTx
                    .Where(t => t.Type == TransactionType.Savings && t.Source != SavingsSource.AddMoney)
                    .Sum(t => t.Amount);

                var remaining = user.DailyAllowance - spent - transferred;

                // Skip when overspent (remaining <= 0)
                if (remaining > 0)
                {
                    var goal = await _db.Goals
                        .Find(g => g.Id == user.AutoSaveGoalId && g.UserId == user.Id)
                        .FirstOrDefaultAsync(stoppingToken);

                    if (goal is not null)
                    {
                        var goalUpdate = Builders<Goal>.Update.Inc(g => g.Saved, remaining);
                        await _db.Goals.UpdateOneAsync(
                            g => g.Id == goal.Id,
                            goalUpdate,
                            cancellationToken: stoppingToken);

                        await _db.Transactions.InsertOneAsync(new Transaction
                        {
                            UserId = user.Id,
                            Type = TransactionType.Savings,
                            GoalId = goal.Id,
                            GoalName = goal.Name,
                            Icon = goal.Icon,
                            Color = goal.Color,
                            Source = SavingsSource.AutoSave,
                            Amount = remaining,
                            Date = DateTime.UtcNow
                        }, cancellationToken: stoppingToken);
                    }
                }

                // Mark today as processed so it only runs once per night
                var userUpdate = Builders<UserProfile>.Update.Set(u => u.LastAutoSaveDatePh, todayKey);
                await _db.Users.UpdateOneAsync(u => u.Id == user.Id, userUpdate, cancellationToken: stoppingToken);
            }
        }
    }
}