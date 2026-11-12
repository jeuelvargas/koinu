using Koinu.Models;

namespace Koinu.Services.Contracts;

/// <summary>
/// The bell panel in the header.
/// Used by: NotificationsPanel, AppState.
/// </summary>
public interface INotificationService
{
    Task<List<AppNotification>> GetLatestAsync(int count = 10);
    Task<int> GetUnreadCountAsync();
    Task MarkAllReadAsync();
}
