using MediCare.Data.Entities;
using MediCare.Data.Repositories;
using Microsoft.EntityFrameworkCore;

namespace MediCare.Services.Interface;

public interface INotifier
{
    Task PushAsync(string userId, string title, string message, string kind);
}
