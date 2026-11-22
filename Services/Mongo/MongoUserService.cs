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

    public MongoUserService(MongoDbContext db, UserSession session, ProtectedLocalStorage localStorage)
    {
        _db = db;
        _session = session;
        _localStorage = localStorage;
    }

    public async Task<UserProfile?> GetCurrentUserAsync()
    {
        if (!_db.IsConnected) return null;

        if (string.IsNullOrEmpty(_session.UserId))
        {
            try
            {
                var stored = await _localStorage.GetAsync<string>("koinu_user_id");
                if (stored.Success) _session.UserId = stored.Value;
            }
            catch { /* Prerendering phase */ }
        }

        if (string.IsNullOrEmpty(_session.UserId)) return null;
        return await _db.Users.Find(u => u.Id == _session.UserId).FirstOrDefaultAsync();
    }
}