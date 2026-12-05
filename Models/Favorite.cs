namespace Koinu.Models;

/// <summary>
/// A favorite expense the student logs often, e.g. Fare ₱20.
/// Tapping it on the Dashboard adds the expense in one tap.
/// The category's name, icon and color are looked up live, so renaming a category updates its favorites.
/// </summary>
public class Favorite
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string UserId { get; set; } = "";
    public string CategoryId { get; set; } = "";
    public decimal Amount { get; set; }
    public string? Note { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
