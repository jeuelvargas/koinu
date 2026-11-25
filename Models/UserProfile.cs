namespace Koinu.Models;

/// <summary>The signed-in student. Shown in the sidebar, header and greeting.</summary>
public class UserProfile
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");    
    //new user gets auto generated Id
    public string FullName { get; set; } = "";
    public string Email { get; set; } = "";
    public decimal DailyAllowance { get; set; }
    public bool AutoSaveEnabled { get; set; }
    public string? AutoSaveGoalId { get; set; }

    public string PasswordHash { get; set; } = "";
    public string? LastAutoSaveDatePh { get; set; }
    public int FailedLoginAttempts { get; set; }
    public DateTime? LockoutEndUtc { get; set; }

    /// <summary>First letter for the round avatar, e.g. "R".</summary>
    public string Initial => string.IsNullOrWhiteSpace(FullName) ? "?" : FullName.Trim()[..1].ToUpperInvariant();

    /// <summary>"Rhia" from "Rhia Santos" for "Good morning, Rhia!".</summary>
    public string FirstName => FullName.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault() ?? "there";
}
