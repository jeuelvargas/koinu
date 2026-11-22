namespace Koinu.Models;

/// <summary>Expense category: Fare, Food / Snacks, Printing, Supplies or one the student created.</summary>
public class Category
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
   public string UserId { get; set; } = "";
    public string Name { get; set; } = "";
    /// <summary>Icon name from Components/Shared/Icon.razor, e.g. "coffee".</summary>
    public string Icon { get; set; } = "tag";
    /// <summary>Color token: lavender, butter, pink, mint or rose.</summary>
    public string Color { get; set; } = "lavender";
    /// <summary>True for the 4 built-in categories.</summary>
    public bool IsDefault { get; set; }
}
