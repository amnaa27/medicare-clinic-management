using MediCare.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace MediCare.Data.Repositories.Interface;

public interface IDoctorRepository : IRepository<Doctor>
{
    Task<Doctor?> GetWithDetailsAsync(int id);
    Task<Doctor?> GetByUserIdAsync(string userId);
    Task<List<Doctor>> SearchAsync(int? specializationId, string? city, string? name, DayOfWeek? day);
}
