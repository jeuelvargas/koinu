using Microsoft.AspNetCore.Components.Server.ProtectedBrowserStorage;
using Koinu.Models;
using Koinu.Services.Contracts;

namespace Koinu.Services.Mongo;

/// <summary>
/// Last step of "Continue with Google": turns the one-time code into a logged-in
/// session, the same way a normal login does (UserSession + browser storage).
/// </summary>
public class MongoExternalAuthService : IExternalAuthService
{
    private readonly ExternalLoginService _logins;
    private readonly ExternalProviders _providers;
    private readonly UserSession _session;
    private readonly AppState _appState;
    private readonly ProtectedLocalStorage _localStorage;
    private readonly ProtectedSessionStorage _sessionStorage;

    public MongoExternalAuthService(
        ExternalLoginService logins,
        ExternalProviders providers,
        UserSession session,
        AppState appState,
        ProtectedLocalStorage localStorage,
        ProtectedSessionStorage sessionStorage)
    {
        _logins = logins;
        _providers = providers;
        _session = session;
        _appState = appState;
        _localStorage = localStorage;
        _sessionStorage = sessionStorage;
    }

    public IReadOnlyList<string> EnabledProviders => _providers.Enabled;

    public async Task<ServiceResult> CompleteAsync(string? code)
    {
        var userId = _logins.Redeem(code);
        if (userId is null) return ServiceResult.Fail(ExternalErrors.Expired);

        _session.UserId = userId;
        await _localStorage.SetAsync("koinu_user_id", userId);
        await _sessionStorage.DeleteAsync("koinu_user_id");
        await _appState.RefreshAsync();

        return ServiceResult.Ok();
    }
}
