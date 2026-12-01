using MediCare.Data.Entities;
using MediCare.Data.Repositories.Interface;
using Microsoft.EntityFrameworkCore;

namespace MediCare.Data.Repositories.Implementation;

public class AppointmentRepository : Repository<Appointment>, IAppointmentRepository
{
    private static readonly AppointmentStatus[] Blocking = { AppointmentStatus.Pending, AppointmentStatus.Confirmed };

    public AppointmentRepository(ApplicationDbContext db) : base(db) { }

    public async Task<Appointment?> GetWithDetailsAsync(int id)
    {
        return await Db.Appointments
            .Include(a => a.Doctor).ThenInclude(d => d!.User)
            .Include(a => a.Doctor).ThenInclude(d => d!.Specialization)
            .Include(a => a.Patient).ThenInclude(p => p!.User)
            .FirstOrDefaultAsync(a => a.Id == id);
    }

    public async Task<List<Appointment>> GetForPatientAsync(int patientId)
    {
        return await Db.Appointments
            .Include(a => a.Doctor).ThenInclude(d => d!.User)
            .Include(a => a.Doctor).ThenInclude(d => d!.Specialization)
            .Where(a => a.PatientId == patientId)
            .OrderBy(a => a.Start).ToListAsync();
    }

    public async Task<List<Appointment>> GetForDoctorAsync(int doctorId)
    {
        return await Db.Appointments
            .Include(a => a.Patient).ThenInclude(p => p!.User)
            .Where(a => a.DoctorId == doctorId)
            .OrderBy(a => a.Start).ToListAsync();
    }

    public async Task<List<DateTime>> GetTakenStartsAsync(int doctorId, DateTime from, DateTime to)
    {
        return await Db.Appointments
            .Where(a => a.DoctorId == doctorId && a.Start >= from && a.Start < to && Blocking.Contains(a.Status))
            .Select(a => a.Start).ToListAsync();
    }

    public async Task<bool> PatientBusyAsync(int patientId, DateTime start, int? ignoreId)
    {
        return await Db.Appointments.AnyAsync(a => a.PatientId == patientId && a.Id != ignoreId
            && a.Start == start && Blocking.Contains(a.Status));
    }
}
