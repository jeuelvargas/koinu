namespace Koinu.Services.Mongo;

public class UserSession
{
    public string? UserId { get; set; }
}
// to track logged-in UserId across MongoAuthService, MongoTransactionService, MongoGoalService, and MongoHistoryService.