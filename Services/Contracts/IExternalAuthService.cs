using Koinu.Models;

namespace Koinu.Services.Contracts;

/// <summary>
/// Sign in with Google.
/// Used by: ExternalLoginButtons.razor (the buttons), ExternalFinish.razor (last step of sign-in).
/// </summary>
public interface IExternalAuthService
{
    /// <summary>The providers that are set up, for example "Google". Empty = no buttons.</summary>
    IReadOnlyList<string> EnabledProviders { get; }

    /// <summary>Swaps the one-time code from the sign-in redirect for a logged-in session.</summary>
    Task<ServiceResult> CompleteAsync(string? code);
}
