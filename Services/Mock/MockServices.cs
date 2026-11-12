using Koinu.Models;
using Koinu.Services.Contracts;

namespace Koinu.Services.Mock;

// =====================================================================
// MOCK SERVICES (UI phase only)
// Each class pretends to be the backend so every page works today.
// The backend team writes real versions of these with the SAME method
// names, then swaps them in Program.cs. No .razor file needs to change.
// =====================================================================

public class MockAuthService(MockDataStore store) : IAuthService
{
    public Task<ServiceResult> LoginAsync(string email, string password, bool rememberMe)
    {
        // Demo rule: any email + a password of at least 8 characters works.
        if (!email.Contains('@') || password.Length < 8)
            return Task.FromResult(ServiceResult.Fail("Wrong email or password. Please try again."));

        lock (store.Lock) store.User.Email = email.Trim().ToLowerInvariant();
        return Task.FromResult(ServiceResult.Ok());
    }

    public Task<ServiceResult> RegisterAsync(RegisterRequest r)
    {
        lock (store.Lock)
        {
            store.User.FullName = r.FullName.Trim();
            store.User.Email = r.Email.Trim().ToLowerInvariant();
            store.User.DailyAllowance = r.DailyAllowance;
        }
        return Task.FromResult(ServiceResult.Ok());
    }

    public Task LogoutAsync() => Task.CompletedTask;

    public Task SendPasswordResetAsync(string email) => Task.CompletedTask;
}

public class MockUserService(MockDataStore store) : IUserService
{
    public Task<UserProfile?> GetCurrentUserAsync() => Task.FromResult<UserProfile?>(store.User);
}

public class MockBudgetService(MockDataStore store) : IBudgetService
{
    public Task<DaySummary> GetTodaySummaryAsync()
    {
        lock (store.Lock)
        {
            var today = store.Transactions.Where(t => t.Date.Date == DateTime.Today).ToList();
            var spent = today.Where(t => t.Type == TransactionType.Expense).Sum(t => t.Amount);
            var moved = today.Where(t => t.Type == TransactionType.Savings && t.Source != SavingsSource.AddMoney).Sum(t => t.Amount);
            return Task.FromResult(new DaySummary(store.User.DailyAllowance, spent, moved));
        }
    }
}

public class MockTransactionService(MockDataStore store) : ITransactionService
{
    public Task<List<Transaction>> GetTodayExpensesAsync()
    {
        lock (store.Lock)
            return Task.FromResult(store.Transactions
                .Where(t => t.Type == TransactionType.Expense && t.Date.Date == DateTime.Today)
                .OrderByDescending(t => t.Date).ToList());
    }

    public Task<List<Transaction>> GetRecentAsync(int count)
    {
        lock (store.Lock)
            return Task.FromResult(store.Transactions.OrderByDescending(t => t.Date).Take(count).ToList());
    }

    public Task<ServiceResult> AddExpenseAsync(ExpenseInput input)
    {
        lock (store.Lock)
        {
            var c = store.FindCategory(input.CategoryId);
            if (c is null) return Task.FromResult(ServiceResult.Fail("Choose a category."));
            store.Transactions.Add(new Transaction
            {
                Type = TransactionType.Expense, Amount = Math.Round(input.Amount, 2),
                CategoryId = c.Id, CategoryName = c.Name, Icon = c.Icon, Color = c.Color,
                Note = string.IsNullOrWhiteSpace(input.Note) ? null : input.Note.Trim(), Date = DateTime.Now
            });
        }
        return Task.FromResult(ServiceResult.Ok());
    }

    public Task<ServiceResult> UpdateExpenseAsync(string id, ExpenseInput input)
    {
        lock (store.Lock)
        {
            var t = store.Transactions.FirstOrDefault(x => x.Id == id && x.Type == TransactionType.Expense);
            var c = store.FindCategory(input.CategoryId);
            if (t is null || c is null) return Task.FromResult(ServiceResult.Fail("Expense not found."));
            t.Amount = Math.Round(input.Amount, 2);
            t.CategoryId = c.Id; t.CategoryName = c.Name; t.Icon = c.Icon; t.Color = c.Color;
            t.Note = string.IsNullOrWhiteSpace(input.Note) ? null : input.Note.Trim();
        }
        return Task.FromResult(ServiceResult.Ok());
    }

    public Task<ServiceResult> DeleteAsync(string id)
    {
        lock (store.Lock)
        {
            var t = store.Transactions.FirstOrDefault(x => x.Id == id);
            if (t is null) return Task.FromResult(ServiceResult.Fail("Transaction not found."));
            store.Transactions.Remove(t);
            if (t.Type == TransactionType.Savings && store.Goals.FirstOrDefault(g => g.Id == t.GoalId) is { } goal)
                goal.Saved = Math.Max(0, goal.Saved - t.Amount);
        }
        return Task.FromResult(ServiceResult.Ok());
    }
}

public class MockCategoryService(MockDataStore store) : ICategoryService
{
    public Task<List<Category>> GetAllAsync()
    {
        lock (store.Lock) return Task.FromResult(store.Categories.ToList());
    }

    public Task<ServiceResult<Category>> CreateAsync(string name, string icon, string color)
    {
        name = name.Trim();
        if (name.Length is < 1 or > 24)
            return Task.FromResult(ServiceResult<Category>.Fail("Use 1 to 24 characters for the name."));
        lock (store.Lock)
        {
            if (store.Categories.Any(c => c.Name.Equals(name, StringComparison.OrdinalIgnoreCase)))
                return Task.FromResult(ServiceResult<Category>.Fail("You already have a category with that name."));
            var category = new Category { Name = name, Icon = icon, Color = color };
            store.Categories.Add(category);
            return Task.FromResult(ServiceResult<Category>.Ok(category));
        }
    }
}

public class MockGoalService(MockDataStore store) : IGoalService
{
    public Task<List<Goal>> GetAllAsync()
    {
        lock (store.Lock) return Task.FromResult(store.Goals.OrderBy(g => g.CreatedAt).ToList());
    }

    public Task<Goal?> GetAsync(string id)
    {
        lock (store.Lock) return Task.FromResult(store.Goals.FirstOrDefault(g => g.Id == id));
    }

    public Task<ServiceResult<Goal>> CreateAsync(GoalInput input)
    {
        var goal = new Goal
        {
            Name = input.Name.Trim(), Target = Math.Round(input.Target, 2), Icon = input.Icon, Color = input.Color,
            Description = string.IsNullOrWhiteSpace(input.Description) ? null : input.Description.Trim()
        };
        lock (store.Lock) store.Goals.Add(goal);
        return Task.FromResult(ServiceResult<Goal>.Ok(goal));
    }

    public Task<ServiceResult> UpdateAsync(string id, GoalInput input)
    {
        lock (store.Lock)
        {
            var g = store.Goals.FirstOrDefault(x => x.Id == id);
            if (g is null) return Task.FromResult(ServiceResult.Fail("Goal not found."));
            g.Name = input.Name.Trim(); g.Target = Math.Round(input.Target, 2); g.Icon = input.Icon; g.Color = input.Color;
            g.Description = string.IsNullOrWhiteSpace(input.Description) ? null : input.Description.Trim();
            foreach (var t in store.Transactions.Where(t => t.GoalId == id)) t.GoalName = g.Name;
        }
        return Task.FromResult(ServiceResult.Ok());
    }

    public Task<ServiceResult> DeleteAsync(string id)
    {
        lock (store.Lock) store.Goals.RemoveAll(g => g.Id == id);
        return Task.FromResult(ServiceResult.Ok());
    }

    public Task<ServiceResult> AddMoneyAsync(string goalId, decimal amount)
    {
        if (amount <= 0) return Task.FromResult(ServiceResult.Fail("Enter an amount greater than ₱0."));
        lock (store.Lock)
        {
            var g = store.Goals.FirstOrDefault(x => x.Id == goalId);
            if (g is null) return Task.FromResult(ServiceResult.Fail("Goal not found."));
            g.Saved += Math.Round(amount, 2);
            store.Transactions.Add(new Transaction
            {
                Type = TransactionType.Savings, Amount = Math.Round(amount, 2), CategoryId = "savings", CategoryName = "Savings",
                Icon = "piggy", Color = "rose", GoalId = g.Id, GoalName = g.Name, Source = SavingsSource.AddMoney, Date = DateTime.Now
            });
        }
        return Task.FromResult(ServiceResult.Ok());
    }

    public Task<List<Transaction>> GetContributionsAsync(string goalId)
    {
        lock (store.Lock)
            return Task.FromResult(store.Transactions.Where(t => t.GoalId == goalId).OrderByDescending(t => t.Date).ToList());
    }
}

public class MockNotificationService(MockDataStore store) : INotificationService
{
    public Task<List<AppNotification>> GetLatestAsync(int count = 10)
    {
        lock (store.Lock) return Task.FromResult(store.Notifications.OrderByDescending(n => n.CreatedAt).Take(count).ToList());
    }

    public Task<int> GetUnreadCountAsync()
    {
        lock (store.Lock) return Task.FromResult(store.Notifications.Count(n => !n.IsRead));
    }

    public Task MarkAllReadAsync()
    {
        lock (store.Lock) store.Notifications.ForEach(n => n.IsRead = true);
        return Task.CompletedTask;
    }
}
