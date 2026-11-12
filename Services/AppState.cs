using Koinu.Models;
using Koinu.Services.Contracts;

namespace Koinu.Services;

/// <summary>
/// The signed-in student for this browser tab, shared by the layout (sidebar,
/// avatar) and the pages. Call RefreshAsync() after a change so all update.
/// </summary>
public class AppState(IUserService users)
{
    private Task? _loading;

    public UserProfile? User { get; private set; }

    public event Action? Changed;

    /// <summary>Loads the student once per tab.</summary>
    public Task EnsureLoadedAsync() => _loading ??= RefreshCoreAsync();

    public async Task RefreshAsync()
    {
        await RefreshCoreAsync();
        Changed?.Invoke();
    }

    private async Task RefreshCoreAsync()
    {
        User = await users.GetCurrentUserAsync();
    }
}
