namespace Koinu.Models;

/// <summary>A savings goal (also called a "stash"), e.g. New Headphones ₱750 / ₱1,500.</summary>
public class Goal
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string UserId { get; set; } = "";
    public string Name { get; set; } = "";
    public string Icon { get; set; } = "star";
    public string Color { get; set; } = "lavender";
    public string? Description { get; set; }
    public decimal Target { get; set; }
    public decimal Saved { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.Now;

    public int Percent => Target <= 0 ? 0 : (int)Math.Min(100, Math.Floor(Saved / Target * 100));
    public decimal Remaining => Math.Max(0, Target - Saved);
}
