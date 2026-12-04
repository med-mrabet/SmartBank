using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace SmartBank.API.Hubs
{
    /// <summary>
    /// Live notification hub, mapped at /hubs/notification.
    /// Clients connect with their JWT (access_token query string or Authorization header)
    /// and listen for the "Receivenotification" method: (string message, string title).
    /// </summary>
    [Authorize]
    public class NotificationHub : Hub
    {
        public const string Path = "/hubs/notification";
        public const string ReceiveMethod = "Receivenotification";
    }

    /// <summary>
    /// Maps SignalR users to the "uid" claim that AuthService puts in the JWT,
    /// so Clients.User(userId) targets the right person.
    /// </summary>
    public class UidUserIdProvider : IUserIdProvider
    {
        public string? GetUserId(HubConnectionContext connection)
            => connection.User?.FindFirst("uid")?.Value;
    }
}
