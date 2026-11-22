namespace Koinu.Models;

public enum TransactionType { Expense, Savings }

/// <summary>Where savings money came from.</summary>
public enum SavingsSource
{
    /// <summary>"Transfer to Savings" from today's allowance (teammate's Transfer page).</summary>
    Transfer,
    /// <summary>Nightly Auto-Save of the leftover allowance.</summary>
    AutoSave,
    /// <summary>"Add Money" on a goal: extra money, not from today's allowance.</summary>
    AddMoney
}

/// <summary>One expense or one savings deposit. Used by Dashboard, Daily Expenses, Goal Details and History.</summary>
public class Transaction
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
   public string UserId { get; set; } = "";
    public TransactionType Type { get; set; }
    public decimal Amount { get; set; }

    // Expense details
    public string CategoryId { get; set; } = "";
    public string CategoryName { get; set; } = "";
    public string Icon { get; set; } = "tag";
    public string Color { get; set; } = "lavender";
    public string? Note { get; set; }

    // Savings details
    public string? GoalId { get; set; }
    public string? GoalName { get; set; }
    public SavingsSource? Source { get; set; }

    /// <summary>Local date and time (Philippine time).</summary>
    public DateTime Date { get; set; } = DateTime.Now;

    /// <summary>Text shown as the row title.</summary>
    public string Title => Type == TransactionType.Savings
        ? Source switch
        {
            SavingsSource.AutoSave => "Auto-Save",
            SavingsSource.AddMoney => "Added money",
            _ => "Savings Transfer"
        }
        : (string.IsNullOrWhiteSpace(Note) ? CategoryName : Note!);
}
