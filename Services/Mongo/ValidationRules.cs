using System.Text.RegularExpressions;
using Koinu.Models;

namespace Koinu.Services.Mongo;

public static class ValidationRules
{
    //limit in terms of money
    public const decimal MinAllowance = 1m;
    public const decimal MaxAllowance = 5_000m;
    public const decimal MinExpense = 0.01m;
    public const decimal MaxExpense = 10_000m;
    public const decimal MinGoalTarget = 1m;
    public const decimal MaxGoalTarget = 1_000_000m;

    public const decimal MaxAddMoney = 100_000m;


    //text length limits

    public const int MaxFullNameLength = 50;
    public const int MaxGoalNameLength = 40;
    public const int MaxCategoryNameLength = 20;
    public const int MaxNoteLength = 100;
    public const int MaxGoalDescriptionLength = 200;
    public const int MaxEmailLength = 100;

    // Item count limits per user
    public const int MaxGoalsPerUser = 10;
    public const int MaxCustomCategoriesPerUser = 12;
    public const int MinCategoriesPerUser = 3;
    public const int MaxFavoritesPerUser = 6;

    //round off money to 2 decimal places
    public static decimal RoundMoney(decimal amount)
        => Math.Round(amount, 2, MidpointRounding.AwayFromZero);

    // Checks that email looks like name@domain.com and is <= 100 chars
    public static bool IsValidEmail(string? email)
    {
        if(string.IsNullOrWhiteSpace(email))return false;
        var trimmed = email.Trim();
        if (trimmed.Length > MaxEmailLength) return false;
        return EmailPattern.IsMatch(trimmed);
    }  
    public static ServiceResult ValidateAllowance(decimal allowance)
    {
        var rounded = RoundMoney(allowance);
        if (rounded < MinAllowance || rounded > MaxAllowance)
            return ServiceResult.Fail($"Daily allowance must be between ₱{MinAllowance:N0} and ₱{MaxAllowance:N0}.");
        return ServiceResult.Ok();
    }  

    public static ServiceResult ValidateGoalInput(GoalInput input)
    {
        if (string.IsNullOrWhiteSpace(input.Name))
            return ServiceResult.Fail("Goal name is required.");

        if (input.Name.Trim().Length > MaxGoalNameLength)
            return ServiceResult.Fail($"Goal name must be {MaxGoalNameLength} characters or fewer.");

        if (!string.IsNullOrEmpty(input.Description) && input.Description.Trim().Length > MaxGoalDescriptionLength)
            return ServiceResult.Fail($"Description must be {MaxGoalDescriptionLength} characters or fewer.");

        var target = RoundMoney(input.Target);
        if (target < MinGoalTarget || target > MaxGoalTarget)
            return ServiceResult.Fail($"Goal target must be between ₱{MinGoalTarget:N0} and ₱{MaxGoalTarget:N0}.");

        return ServiceResult.Ok();
    }

    private static readonly Regex EmailPattern = new(@"^[^@\s]+@[^@\s]+\.[a-zA-Z]{2,}$", RegexOptions.Compiled);
}