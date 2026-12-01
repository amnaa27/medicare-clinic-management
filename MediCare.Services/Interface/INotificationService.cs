using MediCare.Data.Entities;
using MediCare.Data.Repositories;
using Microsoft.EntityFrameworkCore;

namespace MediCare.Services.Interface;

public interface INotificationService
{
    Task SendAsync(Notification notification);
    Task<List<Notification>> GetForUserAsync(string userId);
    Task<int> UnreadCountAsync(string userId);
    Task MarkAllReadAsync(string userId);
}
