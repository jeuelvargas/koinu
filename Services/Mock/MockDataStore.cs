using Koinu.Models;

namespace Koinu.Services.Mock;

/// <summary>
/// FAKE DATABASE for the UI phase. Everything lives in memory and resets when
/// the app restarts. Sample data = Rhia from the Figma design.
/// BACKEND TEAM: delete this folder once the MongoDB services are ready.
/// </summary>
public class MockDataStore
{
    public readonly object Lock = new();

    public UserProfile User { get; set; } = new()
    {
        Id = "user-rhia",
        FullName = "Rhia Santos",
        Email = "rhia@student.com",
        DailyAllowance = 500m,
        AutoSaveEnabled = true,
        AutoSaveGoalId = "goal-headphones"
    };

    public List<Category> Categories { get; } =
    [
        new() { Id = "fare", Name = "Fare", Icon = "bus", Color = "lavender", IsDefault = true },
        new() { Id = "food", Name = "Food / Snacks", Icon = "utensils", Color = "butter", IsDefault = true },
        new() { Id = "printing", Name = "Printing", Icon = "printer", Color = "pink", IsDefault = true },
        new() { Id = "supplies", Name = "Supplies", Icon = "pencil", Color = "mint", IsDefault = true },
    ];

    public List<Goal> Goals { get; } =
    [
        new() { Id = "goal-headphones", Name = "New Headphones", Icon = "headphones", Color = "lavender", Target = 1500m, Saved = 750m, Description = "Wireless ones for online classes" },
        new() { Id = "goal-emergency", Name = "Emergency Fund", Icon = "shield", Color = "pink", Target = 5000m, Saved = 2000m },
        new() { Id = "goal-supplies", Name = "School Supplies", Icon = "book", Color = "butter", Target = 1000m, Saved = 400m },
        new() { Id = "goal-shoes", Name = "New Shoes", Icon = "star", Color = "mint", Target = 2500m, Saved = 0m },
    ];

    public List<Transaction> Transactions { get; } = new();

    public List<AppNotification> Notifications { get; } = new();

    public MockDataStore()
    {
        var today = DateTime.Today;

        // Today's expenses: ₱180 total, so ₱320 is left of ₱500.
        AddExpense("fare", 25m, "Jeepney Fare", today.AddHours(8).AddMinutes(15));
        AddExpense("printing", 30m, "Printing", today.AddHours(10).AddMinutes(30));
        AddExpense("food", 85m, "Lunch", today.AddHours(12).AddMinutes(10));
        AddExpense("food", 15m, "Snack", today.AddHours(15));
        AddExpense("fare", 25m, "Jeepney Fare", today.AddHours(16).AddMinutes(30));

        // Past savings deposits (they explain the goal amounts above).
        AddSavings("goal-headphones", 100m, SavingsSource.Transfer, today.AddDays(-1).AddHours(17));
        AddSavings("goal-headphones", 150m, SavingsSource.AutoSave, today.AddDays(-2).AddHours(21));
        AddSavings("goal-emergency", 500m, SavingsSource.AddMoney, today.AddDays(-3).AddHours(18));
        AddSavings("goal-supplies", 200m, SavingsSource.Transfer, today.AddDays(-4).AddHours(17));

        Notifications.Add(new() { Kind = "autosave", Title = "Auto-Save moved ₱150.00 to New Headphones", Link = "/savings/goal-headphones", CreatedAt = today.AddDays(-2).AddHours(21) });
        Notifications.Add(new() { Kind = "goal", Title = "Emergency Fund is now 40% complete", Link = "/savings/goal-emergency", CreatedAt = today.AddDays(-3).AddHours(18) });
        Notifications.Add(new() { Kind = "budget", Title = "Heads up: you've used 36% of today's baon", Link = "/expenses", CreatedAt = today.AddHours(12).AddMinutes(10) });
    }

    public Category? FindCategory(string id) => Categories.FirstOrDefault(c => c.Id == id);

    private void AddExpense(string categoryId, decimal amount, string note, DateTime when)
    {
        var c = FindCategory(categoryId)!;
        Transactions.Add(new Transaction
        {
            Type = TransactionType.Expense, Amount = amount, CategoryId = c.Id, CategoryName = c.Name,
            Icon = c.Icon, Color = c.Color, Note = note == c.Name ? null : note, Date = when
        });
    }

    private void AddSavings(string goalId, decimal amount, SavingsSource source, DateTime when)
    {
        var g = Goals.First(x => x.Id == goalId);
        Transactions.Add(new Transaction
        {
            Type = TransactionType.Savings, Amount = amount, CategoryId = "savings", CategoryName = "Savings",
            Icon = "piggy", Color = "rose", GoalId = g.Id, GoalName = g.Name, Source = source, Date = when
        });
    }
}
