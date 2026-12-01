using Microsoft.AspNetCore.Components.Server.ProtectedBrowserStorage;
using MongoDB.Driver;
using Koinu.Models;
using Koinu.Services.Contracts;
using Koinu.Services.Mongo;

namespace Koinu.Services.Repositories;

public class MongoUserService : IUserService
{
    private readonly MongoDbContext _db;
    private readonly UserSession _session;
    private readonly ProtectedLocalStorage _localStorage;
    private readonly ProtectedSessionStorage _sessionStorage;

    public MongoUserService(
        MongoDbContext db,
        UserSession session,
        ProtectedLocalStorage localStorage,
        ProtectedSessionStorage sessionStorage)
    {
        _db = db;
        _session = session;
        _localStorage = localStorage;
        _sessionStorage = sessionStorage;
    }

    public async Task<UserProfile?> GetCurrentUserAsync()
    {
        if (!_db.IsConnected) return null;

        if (string.IsNullOrEmpty(_session.UserId))
        {
            try
            {
                var local = await _localStorage.GetAsync<string>("koinu_user_id");
                if (local.Success && !string.IsNullOrEmpty(local.Value))
                {
                    _session.UserId = local.Value;
                }
                else
                {
                    var session = await _sessionStorage.GetAsync<string>("koinu_user_id");
                    if (session.Success && !string.IsNullOrEmpty(session.Value))
                        _session.UserId = session.Value;
                }
            }
            catch { /* Prerendering phase */ }
        }

        if (string.IsNullOrEmpty(_session.UserId)) return null;
        return await _db.Users.Find(u => u.Id == _session.UserId).FirstOrDefaultAsync();
    }
}