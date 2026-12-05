namespace Koinu.Services;

/// <summary>Which sign-in providers are set up (a ClientId and secret were found).</summary>
public class ExternalProviders
{
    public const string Google = "Google";

    public IReadOnlyList<string> Enabled { get; }

    public ExternalProviders(IEnumerable<string> enabled) => Enabled = enabled.ToList();
}

/// <summary>
/// Short codes go in the /login?error=... address, and this turns them into text.
/// (Showing text from the address directly would let anyone put their own words on our page.)
/// </summary>
public static class ExternalErrors
{
    public const string Cancelled = "cancelled";
    public const string Expired = "expired";
    public const string Exists = "exists";
    public const string NoEmail = "noemail";
    public const string NotSetUp = "notset";
    public const string Failed = "failed";

    public static string Message(string? code) => code switch
    {
        Cancelled => "Sign-in was cancelled or did not finish. Please try again.",
        Expired => "That sign-in expired. Please try again.",
        Exists => "An account with this email already exists. Log in with your password.",
        NoEmail => "We could not get an email address from that account, so we cannot sign you in.",
        NotSetUp => "That sign-in option is not set up on this site.",
        _ => "Sign-in failed. Please try again."
    };
}
