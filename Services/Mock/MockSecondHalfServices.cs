using Koinu.Models;
using Koinu.Services.Contracts;

namespace Koinu.Services.Mock;

// =====================================================================
// MOCK SERVICES for the second-half pages (Transfer, History, Settings).
// Same idea as MockServices.cs: sample data in memory until the backend
// team writes the real versions and swaps them in Program.cs.
// =====================================================================

public class MockSavingsTransferService(MockDataStore store) : ISavingsTransferService
{
    public Task<ServiceResult> TransferAsync(string goalId, decimal amount)
    {
        amount = Math.Round(amount, 2);
        if (amount <= 0) return Task.FromResult(ServiceResult.Fail("Enter an amount greater than ₱0."));

        lock (store.Lock)
        {
            var goal = store.Goals.FirstOrDefault(g => g.Id == goalId);
            if (goal is null) return Task.FromResult(ServiceResult.Fail("Choose a savings goal."));

            // Same math as the Dashboard: allowance - expenses - transfers/Auto-Save today.
            var today = store.Transactions.Where(t => t.Date.Date == DateTime.Today).ToList();
            var spent = today.Where(t => t.Type == TransactionType.Expense).Sum(t => t.Amount);
            var moved = today.Where(t => t.Type == TransactionType.Savings && t.Source != SavingsSource.AddMoney).Sum(t => t.Amount);
            var remaining = store.User.DailyAllowance - spent - moved;

            if (remaining < 0) return Task.FromResult(ServiceResult.Fail("Transfers are paused because you're over budget today."));
            if (amount > remaining) return Task.FromResult(ServiceResult.Fail($"You only have {Fmt.Peso(remaining)} left today."));

            goal.Saved += amount;
            store.Transactions.Add(new Transaction
            {
                Type = TransactionType.Savings, Amount = amount, CategoryId = "savings", CategoryName = "Savings",
                Icon = "piggy", Color = "rose", GoalId = goal.Id, GoalName = goal.Name,
                Source = SavingsSource.Transfer, Date = DateTime.Now
            });
        }
        return Task.FromResult(ServiceResult.Ok());
    }
}

public class MockHistoryService(MockDataStore store) : IHistoryService
{
    public Task<List<Transaction>> GetRangeAsync(DateTime from, DateTime to)
    {
        var start = from.Date;
        var end = to.Date.AddDays(1);
        lock (store.Lock)
            return Task.FromResult(store.Transactions
                .Where(t => t.Date >= start && t.Date < end)
                .OrderByDescending(t => t.Date)
                .ToList());
    }
}

public class MockProfileService(MockDataStore store) : IProfileService
{
    public Task<ServiceResult> UpdateProfileAsync(ProfileInput input)
    {
        if (string.IsNullOrWhiteSpace(input.FullName)) return Task.FromResult(ServiceResult.Fail("Please enter your name."));
        if (!input.Email.Contains('@')) return Task.FromResult(ServiceResult.Fail("Please enter a valid email."));
        if (input.DailyAllowance <= 0) return Task.FromResult(ServiceResult.Fail("Enter a daily allowance greater than ₱0."));

        lock (store.Lock)
        {
            store.User.FullName = input.FullName.Trim();
            store.User.Email = input.Email.Trim().ToLowerInvariant();
            store.User.DailyAllowance = Math.Round(input.DailyAllowance, 2);
        }
        return Task.FromResult(ServiceResult.Ok());
    }

    public Task<ServiceResult> SetAutoSaveAsync(bool enabled, string? goalId)
    {
        lock (store.Lock)
        {
            if (enabled && (goalId is null || store.Goals.All(g => g.Id != goalId)))
                return Task.FromResult(ServiceResult.Fail("Choose a savings goal for Auto-Save first."));
            store.User.AutoSaveEnabled = enabled;
            if (goalId is not null) store.User.AutoSaveGoalId = goalId;
        }
        return Task.FromResult(ServiceResult.Ok());
    }

    public Task<ServiceResult> ChangePasswordAsync(string currentPassword, string newPassword)
    {
        // Demo rule (no real passwords yet): the current password just needs 8+ characters.
        if (currentPassword.Length < 8) return Task.FromResult(ServiceResult.Fail("Your current password is incorrect."));
        if (newPassword.Length < 8) return Task.FromResult(ServiceResult.Fail("Your new password needs at least 8 characters."));
        if (newPassword == currentPassword) return Task.FromResult(ServiceResult.Fail("Choose a password different from your current one."));
        return Task.FromResult(ServiceResult.Ok());
    }
}
