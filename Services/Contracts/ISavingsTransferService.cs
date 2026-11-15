using Koinu.Models;

namespace Koinu.Services.Contracts;

/// <summary>
/// "Transfer to Savings": moves money from TODAY'S remaining allowance into a goal.
/// Used by: Transfer.razor.
/// BACKEND TEAM rules:
/// - Fail when the student is overspent (remaining below ₱0) or the amount is more than what's left today.
/// - On success: add the amount to the goal's Saved, and save a Savings transaction with Source = Transfer.
/// </summary>
public interface ISavingsTransferService
{
    Task<ServiceResult> TransferAsync(string goalId, decimal amount);
}
