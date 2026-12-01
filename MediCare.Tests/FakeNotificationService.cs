using Xunit;
using MediCare.Data;
using MediCare.Data.Entities;
using MediCare.Data.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using MediCare.Services.Interface;

namespace MediCare.Tests;

public class FakeNotificationService : INotificationService
{
    public List<Notification> Sent = new();

    public Task SendAsync(Notification notification)
    {
        Sent.Add(notification);
        return Task.CompletedTask;
    }
    public Task<List<Notification>> GetForUserAsync(string userId) { return Task.FromResult(new List<Notification>()); }
    public Task<int> UnreadCountAsync(string userId) { return Task.FromResult(0); }
    public Task MarkAllReadAsync(string userId) { return Task.CompletedTask; }
}
