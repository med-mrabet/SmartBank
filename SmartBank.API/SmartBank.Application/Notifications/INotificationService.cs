namespace SmartBank.Application.Notifications
{
    /// <summary>
    /// Stores a notification for a user and pushes it to their live connections.
    /// </summary>
    public interface INotificationService
    {
        Task NotifyUserAsync(Guid userId, string title, string description, CancellationToken cancellationToken = default);
    }
}
