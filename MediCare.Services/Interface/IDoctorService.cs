using MediCare.Data.Entities;
using MediCare.Data.Repositories;
using Microsoft.EntityFrameworkCore;

namespace MediCare.Services.Interface;

public interface IDoctorService
{
    Task<List<Doctor>> SearchAsync(int? specializationId, string? city, string? name, DayOfWeek? day);
    Task<Doctor?> GetAsync(int id);
    Task<Doctor?> GetByUserIdAsync(string userId);
    Task CreateDoctorProfileAsync(string userId, int specializationId, string licenseNumber, string? city, decimal? fee);
    Task<List<Specialization>> SpecializationsAsync();
    Task<List<string>> CitiesAsync();
    Task<List<Doctor>> TopDoctorsAsync(int count);
    Task<List<DoctorAvailability>> GetWorkingHoursAsync(int doctorId);
    Task SaveWorkingHoursAsync(int doctorId, Dictionary<DayOfWeek, (TimeSpan? start, TimeSpan? end)> hours);
    Task<List<Vacation>> GetVacationsAsync(int doctorId);
    Task<string?> AddVacationAsync(int doctorId, DateTime start, DateTime end, string? reason);
    Task RemoveVacationAsync(int doctorId, int vacationId);
}
