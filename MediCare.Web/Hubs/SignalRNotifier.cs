using MediCare.Services.Interface;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace MediCare.Web.Hubs;

public class SignalRNotifier : INotifier
{
    private readonly IHubContext<NotificationHub> _hub;

    public SignalRNotifier(IHubContext<NotificationHub> hub)
    {
        _hub = hub;
    }

    public async Task PushAsync(string userId, string title, string message, string kind)
    {
        await _hub.Clients.User(userId).SendAsync("ReceiveNotification", title, message, kind);
    }
}
