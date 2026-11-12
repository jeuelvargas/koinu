namespace Koinu.Models;

/// <summary>Today's numbers for the Dashboard and Daily Expenses.</summary>
public record DaySummary(decimal Allowance, decimal Spent, decimal Transferred)
{
    public decimal Remaining => Allowance - Spent - Transferred;
    public bool Overspent => Remaining < 0;
}

/// <summary>One item in the bell (notifications) panel.</summary>
public class AppNotification
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    /// <summary>"autosave", "goal" or "budget".</summary>
    public string Kind { get; set; } = "goal";
    public string Title { get; set; } = "";
    public string Link { get; set; } = "/dashboard";
    public bool IsRead { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.Now;
}

/// <summary>What the Add / Edit Expense form sends.</summary>
public class ExpenseInput
{
    public decimal Amount { get; set; }
    public string CategoryId { get; set; } = "";
    public string? Note { get; set; }
}

/// <summary>What the Create / Edit Goal form sends.</summary>
public class GoalInput
{
    public string Name { get; set; } = "";
    public decimal Target { get; set; }
    public string Icon { get; set; } = "star";
    public string Color { get; set; } = "lavender";
    public string? Description { get; set; }
}

/// <summary>What the Register form sends.</summary>
public class RegisterRequest
{
    public string FullName { get; set; } = "";
    public string Email { get; set; } = "";
    public string Password { get; set; } = "";
    public decimal DailyAllowance { get; set; }
}

/// <summary>Answer from a service: success, or an error message to show the student.</summary>
public record ServiceResult(bool Success, string? Error = null)
{
    public static ServiceResult Ok() => new(true);
    public static ServiceResult Fail(string error) => new(false, error);
}

/// <summary>Same as ServiceResult but also returns the created item.</summary>
public record ServiceResult<T>(bool Success, T? Value, string? Error = null)
{
    public static ServiceResult<T> Ok(T value) => new(true, value);
    public static ServiceResult<T> Fail(string error) => new(false, default, error);
}
