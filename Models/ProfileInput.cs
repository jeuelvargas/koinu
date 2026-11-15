namespace Koinu.Models;

/// <summary>What the Edit Profile form on Settings sends.</summary>
public class ProfileInput
{
    public string FullName { get; set; } = "";
    public string Email { get; set; } = "";
    public decimal DailyAllowance { get; set; }
}
