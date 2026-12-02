using FinTracker.Hubs;
using Microsoft.AspNetCore.SignalR;

namespace FinTracker.Services;

public class SignalRNotificationService : INotificationService
{
    private readonly IHubContext<NotificationHub> _hub;
    public SignalRNotificationService(IHubContext<NotificationHub> hub) => _hub = hub;

    public Task SendToUserAsync(string userId, string message) =>
        _hub.Clients.Group($"user:{userId}").SendAsync("ReceiveNotification", message);
}
