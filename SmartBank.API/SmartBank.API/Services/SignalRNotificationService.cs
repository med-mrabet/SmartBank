using Microsoft.AspNetCore.SignalR;
using SmartBank.API.Hubs;
using SmartBank.Application.Notifications;
using SmartBank.Application.Persistence;
using SmartBank.Domain.Entities;

namespace SmartBank.API.Services
{
    public class SignalRNotificationService : INotificationService
    {
        private readonly INotificationRepository _notificationRepository;
        private readonly IHubContext<NotificationHub> _hubContext;
        private readonly ILogger<SignalRNotificationService> _logger;

        public SignalRNotificationService(
            INotificationRepository notificationRepository,
            IHubContext<NotificationHub> hubContext,
            ILogger<SignalRNotificationService> logger)
        {
            _notificationRepository = notificationRepository;
            _hubContext = hubContext;
            _logger = logger;
        }

        public async Task NotifyUserAsync(Guid userId, string title, string description, CancellationToken cancellationToken = default)
        {
            // Persist first so the user still sees it later if they are offline.
            await _notificationRepository.AddAsync(new Notification
            {
                UserId = userId,
                Title = title,
                Description = description,
                IsRead = false
            });

            try
            {
                await _hubContext.Clients.User(userId.ToString())
                    .SendAsync(NotificationHub.ReceiveMethod, description, title, cancellationToken);
            }
            catch (Exception ex)
            {
                // A failed live push must not fail the banking operation that triggered it.
                _logger.LogWarning(ex, "Could not push live notification to user {UserId}", userId);
            }
        }
    }
}
