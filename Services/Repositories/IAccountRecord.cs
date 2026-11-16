namespace Koinu.Services.Repositories;

public sealed class AccountRecord
{
    public string Id { get; set; } = "";
    public string NormalizedEmail { get; set; } = "";
    public string PasswordHash { get; set; } = "";
}