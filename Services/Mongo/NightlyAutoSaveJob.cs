using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using MongoDB.Driver;
using Koinu.Models;

namespace Koinu.Services.Mongo;

public class NightlyAutoSaveJob : BackgroundService
{
    private readonly MongoDbContext _db;
    private readonly ILogger<NightlyAutoSaveJob> _logger;

    public NightlyAutoSaveJob(MongoDbContext db, ILogger<NightlyAutoSaveJob> logger)
    {
        _db = db;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(1));

        try
        {
            while (await timer.WaitForNextTickAsync(stoppingToken))
            {
                try
                {
                    await RunOnceAsync(stoppingToken);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
                catch (Exception ex)
                {
                    // MongoDB down, timeout, etc. Log it and try again next minute.
                    _logger.LogError(ex, "Nightly auto-save check failed. Will retry next minute.");
                }
            }
        }
        catch (OperationCanceledException)
        {
            // App is shutting down. This is normal.
        }
    }

    private async Task RunOnceAsync(CancellationToken stoppingToken)
    {
        if (!_db.IsConnected) return;

        var nowPh = PhilippineTime.Now;
        if (nowPh.Hour < 21) return; // Wait until 9:00 PM PHT

        var todayKey = nowPh.ToString("yyyy-MM-dd");
        var (startUtc, endUtc) = PhilippineTime.GetTodayUtcRange();

        var eligibleUsers = await _db.Users
            .Find(u => u.AutoSaveEnabled
                    && !string.IsNullOrEmpty(u.AutoSaveGoalId)
                    && u.LastAutoSaveDatePh != todayKey)
            .ToListAsync(stoppingToken);

        foreach (var user in eligibleUsers)
        {
            try
            {
                var todayTx = await _db.Transactions
                    .Find(t => t.UserId == user.Id && t.Date >= startUtc && t.Date <= endUtc)
                    .ToListAsync(stoppingToken);

                var spent = todayTx
                    .Where(t => t.Type == TransactionType.Expense)
                    .Sum(t => t.Amount);

                var transferred = todayTx
                    .Where(t => t.Type == TransactionType.Savings)
                    .Sum(t => t.Amount);

                var remaining = ValidationRules.RoundMoney(user.DailyAllowance - spent - transferred);
                var goalCompleted = false;

                // Skip when overspent (remaining <= 0)
                if (remaining > 0)
                {
                    var goal = await _db.Goals
                        .Find(g => g.Id == user.AutoSaveGoalId && g.UserId == user.Id)
                        .FirstOrDefaultAsync(stoppingToken);

                    if (goal is not null)
                    {
                        var needed = ValidationRules.RoundMoney(goal.Target - goal.Saved);

                        if (needed <= 0m)
                        {
                            // Goal already met its target; turn off Auto-Save and leave remaining allowance untouched
                            goalCompleted = true;
                        }
                        else
                        {
                            var toSave = Math.Min(remaining, needed);

                            var goalUpdate = Builders<Goal>.Update.Inc(g => g.Saved, toSave);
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
                                Amount = toSave,
                                Date = DateTime.UtcNow
                            }, cancellationToken: stoppingToken);

                            if ((goal.Saved + toSave) >= goal.Target)
                            {
                                goalCompleted = true;
                            }
                        }
                    }
                }

                // Mark today as processed (and disable Auto-Save if the goal just reached 100%)
                var userUpdate = goalCompleted
                    ? Builders<UserProfile>.Update
                        .Set(u => u.LastAutoSaveDatePh, todayKey)
                        .Set(u => u.AutoSaveEnabled, false)
                        .Set(u => u.AutoSaveGoalId, null)
                    : Builders<UserProfile>.Update
                        .Set(u => u.LastAutoSaveDatePh, todayKey);

                await _db.Users.UpdateOneAsync(u => u.Id == user.Id, userUpdate, cancellationToken: stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                // One user failing should not stop the others.
                _logger.LogError(ex, "Auto-save failed for user {UserId}.", user.Id);
            }
        }
    }
}