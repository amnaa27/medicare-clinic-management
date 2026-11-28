using MediCare.Data.Entities;
using MediCare.Data.Repositories;
using Microsoft.EntityFrameworkCore;

namespace MediCare.Services;

// pushes a live message to the browser (implemented with SignalR in the Web project)
public interface INotifier
{
    Task PushAsync(string userId, string title, string message, string kind);
}

public interface INotificationService
{
    Task SendAsync(Notification notification);
    Task<List<Notification>> GetForUserAsync(string userId);
    Task<int> UnreadCountAsync(string userId);
    Task MarkAllReadAsync(string userId);
}

public class NotificationService : INotificationService
{
    private readonly IUnitOfWork _uow;
    private readonly INotifier _notifier;
    private readonly ISmsSender _sms;
    private readonly IEmailSender _email;

    public NotificationService(IUnitOfWork uow, INotifier notifier, ISmsSender sms, IEmailSender email)
    {
        _uow = uow;
        _notifier = notifier;
        _sms = sms;
        _email = email;
    }

    public async Task SendAsync(Notification n)
    {
        var user = await _uow.Users.Query().FirstOrDefaultAsync(u => u.Id == n.UserId);
        if (user == null) return;

        // in app (saved + live with SignalR)
        if (user.NotifyInApp)
        {
            await _uow.Notifications.AddAsync(n);
            await _uow.SaveAsync();
            await _notifier.PushAsync(user.Id, n.Title, n.Message, n.Kind);
        }

        // SMS (Twilio) and email (SendGrid) only for reminders and answers to the patient
        bool external = n.Kind == "reminder" || n.Kind == "confirmed" || n.Kind == "rejected";
        if (external && user.NotifySms && !string.IsNullOrEmpty(user.PhoneNumber))
        {
            await _sms.SendAsync(user.PhoneNumber, n.Title + ": " + n.Message);
        }
        if (external && user.NotifyEmail && !string.IsNullOrEmpty(user.Email))
        {
            await _email.SendAsync(user.Email, "MediCare - " + n.Title, n.Message);
        }
    }

    public async Task<List<Notification>> GetForUserAsync(string userId)
    {
        return await _uow.Notifications.Query().Where(n => n.UserId == userId)
            .OrderByDescending(n => n.CreatedAt).Take(50).ToListAsync();
    }

    public async Task<int> UnreadCountAsync(string userId)
    {
        return await _uow.Notifications.Query().CountAsync(n => n.UserId == userId && !n.IsRead);
    }

    public async Task MarkAllReadAsync(string userId)
    {
        var list = await _uow.Notifications.Query().Where(n => n.UserId == userId && !n.IsRead).ToListAsync();
        foreach (var n in list) n.IsRead = true;
        await _uow.SaveAsync();
    }
}
