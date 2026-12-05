 using Microsoft.Extensions.Options;
using MongoDB.Driver;
using Koinu.Models;

namespace Koinu.Services.Mongo;

public class MongoSettings
{
    public string ConnectionString { get; set; } = string.Empty;
    public string DatabaseName { get; set; } = "koinu_db";
}

public class MongoDbContext
{
    private readonly IMongoDatabase? _database;
    public bool IsConnected => _database is not null;

    public MongoDbContext(IOptions<MongoSettings> options)
    {
        var settings = options.Value;
        if (!string.IsNullOrWhiteSpace(settings.ConnectionString))
        {
            var clientSettings = MongoClientSettings.FromConnectionString(settings.ConnectionString);
            clientSettings.ServerSelectionTimeout = TimeSpan.FromSeconds(5);
            var client = new MongoClient(clientSettings);
            _database = client.GetDatabase(settings.DatabaseName);

            try
            {
                var emailIndex = new CreateIndexModel<UserProfile>(
                    Builders<UserProfile>.IndexKeys.Ascending(u => u.Email),
                    new CreateIndexOptions { Unique = true, Name = "ux_users_email" });
                _database.GetCollection<UserProfile>("users").Indexes.CreateOne(emailIndex);
            }
            catch
            {
                // MongoDB not reachable yet, or old duplicate emails exist. The app still starts.
            }
        }
    }
    

    public IMongoCollection<UserProfile> Users => _database!.GetCollection<UserProfile>("users");
    public IMongoCollection<Category> Categories => _database!.GetCollection<Category>("categories");
    public IMongoCollection<Goal> Goals => _database!.GetCollection<Goal>("goals");
    public IMongoCollection<Transaction> Transactions => _database!.GetCollection<Transaction>("transactions");
    public IMongoCollection<Favorite> Favorites => _database!.GetCollection<Favorite>("favorites");
}