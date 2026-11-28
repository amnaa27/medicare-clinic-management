using MediCare.Data.Entities;
using MediCare.Data.Repositories;
using Microsoft.EntityFrameworkCore;

namespace MediCare.Services;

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

public class DoctorService : IDoctorService
{
    private readonly IUnitOfWork _uow;

    public DoctorService(IUnitOfWork uow)
    {
        _uow = uow;
    }

    public Task<List<Doctor>> SearchAsync(int? specializationId, string? city, string? name, DayOfWeek? day)
    {
        return _uow.Doctors.SearchAsync(specializationId, city, name, day);
    }

    public Task<Doctor?> GetAsync(int id)
    {
        return _uow.Doctors.GetWithDetailsAsync(id);
    }

    public Task<Doctor?> GetByUserIdAsync(string userId)
    {
        return _uow.Doctors.GetByUserIdAsync(userId);
    }

    public async Task CreateDoctorProfileAsync(string userId, int specializationId, string licenseNumber, string? city, decimal? fee)
    {
        var doctor = new Doctor();
        doctor.UserId = userId;
        doctor.SpecializationId = specializationId;
        doctor.LicenseNumber = licenseNumber;
        doctor.City = city ?? "";
        doctor.ConsultationFee = fee ?? 0;
        doctor.IsApproved = false; // the admin has to approve first
        await _uow.Doctors.AddAsync(doctor);
        await _uow.SaveAsync();
    }

    public Task<List<Specialization>> SpecializationsAsync()
    {
        return _uow.Specializations.Query().OrderBy(s => s.Name).ToListAsync();
    }

    public Task<List<string>> CitiesAsync()
    {
        return _uow.Doctors.Query().Where(d => d.City != "").Select(d => d.City).Distinct().ToListAsync();
    }

    public async Task<List<Doctor>> TopDoctorsAsync(int count)
    {
        // most appointments first
        return await _uow.Doctors.Query().Include(d => d.User).Include(d => d.Specialization)
            .Where(d => d.IsApproved)
            .OrderByDescending(d => d.Appointments.Count).Take(count).ToListAsync();
    }

    public Task<List<DoctorAvailability>> GetWorkingHoursAsync(int doctorId)
    {
        return _uow.Availabilities.Query().Where(a => a.DoctorId == doctorId).ToListAsync();
    }

    public async Task SaveWorkingHoursAsync(int doctorId, Dictionary<DayOfWeek, (TimeSpan? start, TimeSpan? end)> hours)
    {
        var old = await _uow.Availabilities.Query().Where(a => a.DoctorId == doctorId).ToListAsync();
        foreach (var o in old) _uow.Availabilities.Remove(o);

        foreach (var item in hours)
        {
            if (item.Value.start == null || item.Value.end == null) continue;
            if (item.Value.end <= item.Value.start) continue;
            await _uow.Availabilities.AddAsync(new DoctorAvailability
            {
                DoctorId = doctorId, Day = item.Key, StartTime = item.Value.start.Value, EndTime = item.Value.end.Value
            });
        }
        await _uow.SaveAsync();
    }

    public Task<List<Vacation>> GetVacationsAsync(int doctorId)
    {
        return _uow.Vacations.Query().Where(v => v.DoctorId == doctorId).OrderBy(v => v.StartDate).ToListAsync();
    }

    public async Task<string?> AddVacationAsync(int doctorId, DateTime start, DateTime end, string? reason)
    {
        if (end < start) return "The end date must be after the start date.";

        // appointments inside the vacation would be a problem
        var endOfDay = end.Date.AddDays(1);
        var clash = await _uow.Appointments.Query().AnyAsync(a => a.DoctorId == doctorId && a.Start >= start.Date && a.Start < endOfDay
            && (a.Status == AppointmentStatus.Pending || a.Status == AppointmentStatus.Confirmed));
        if (clash) return "You already have appointments on these days. Reject or cancel them first.";

        await _uow.Vacations.AddAsync(new Vacation { DoctorId = doctorId, StartDate = start.Date, EndDate = end.Date, Reason = reason ?? "" });
        await _uow.SaveAsync();
        return null;
    }

    public async Task RemoveVacationAsync(int doctorId, int vacationId)
    {
        var v = await _uow.Vacations.Query().FirstOrDefaultAsync(x => x.Id == vacationId && x.DoctorId == doctorId);
        if (v == null) return;
        _uow.Vacations.Remove(v);
        await _uow.SaveAsync();
    }
}
