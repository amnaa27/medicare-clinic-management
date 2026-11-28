using MediCare.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace MediCare.Data.Repositories;

public interface IDoctorRepository : IRepository<Doctor>
{
    Task<Doctor?> GetWithDetailsAsync(int id);
    Task<Doctor?> GetByUserIdAsync(string userId);
    Task<List<Doctor>> SearchAsync(int? specializationId, string? city, string? name, DayOfWeek? day);
}

public class DoctorRepository : Repository<Doctor>, IDoctorRepository
{
    public DoctorRepository(ApplicationDbContext db) : base(db) { }

    public async Task<Doctor?> GetWithDetailsAsync(int id)
    {
        return await Db.Doctors.Include(d => d.User).Include(d => d.Specialization)
            .Include(d => d.Availability).Include(d => d.Vacations)
            .FirstOrDefaultAsync(d => d.Id == id);
    }

    public async Task<Doctor?> GetByUserIdAsync(string userId)
    {
        return await Db.Doctors.Include(d => d.User).Include(d => d.Specialization)
            .FirstOrDefaultAsync(d => d.UserId == userId);
    }

    public async Task<List<Doctor>> SearchAsync(int? specializationId, string? city, string? name, DayOfWeek? day)
    {
        var query = Db.Doctors.Include(d => d.User).Include(d => d.Specialization).Include(d => d.Availability)
            .Where(d => d.IsApproved && !d.User!.IsSuspended);

        if (specializationId.HasValue) query = query.Where(d => d.SpecializationId == specializationId);
        if (!string.IsNullOrWhiteSpace(city)) query = query.Where(d => d.City == city);
        if (!string.IsNullOrWhiteSpace(name)) query = query.Where(d => d.User!.FullName.Contains(name));
        if (day.HasValue) query = query.Where(d => d.Availability.Any(a => a.Day == day));

        return await query.OrderBy(d => d.User!.FullName).ToListAsync();
    }
}

public interface IPatientRepository : IRepository<Patient>
{
    Task<Patient?> GetByUserIdAsync(string userId);
}

public class PatientRepository : Repository<Patient>, IPatientRepository
{
    public PatientRepository(ApplicationDbContext db) : base(db) { }

    public async Task<Patient?> GetByUserIdAsync(string userId)
    {
        return await Db.Patients.Include(p => p.User).FirstOrDefaultAsync(p => p.UserId == userId);
    }
}

public interface IAppointmentRepository : IRepository<Appointment>
{
    Task<Appointment?> GetWithDetailsAsync(int id);
    Task<List<Appointment>> GetForPatientAsync(int patientId);
    Task<List<Appointment>> GetForDoctorAsync(int doctorId);
    Task<List<DateTime>> GetTakenStartsAsync(int doctorId, DateTime from, DateTime to);
    Task<bool> PatientBusyAsync(int patientId, DateTime start, int? ignoreId);
}

public class AppointmentRepository : Repository<Appointment>, IAppointmentRepository
{
    // pending and confirmed appointments block the time slot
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

public interface IMedicalRecordRepository : IRepository<MedicalRecord>
{
    Task<MedicalRecord?> GetWithDetailsAsync(int id);
    Task<List<MedicalRecord>> GetForPatientAsync(int patientId);
    Task<List<MedicalRecord>> GetForDoctorAsync(int doctorId);
}

public class MedicalRecordRepository : Repository<MedicalRecord>, IMedicalRecordRepository
{
    public MedicalRecordRepository(ApplicationDbContext db) : base(db) { }

    public async Task<MedicalRecord?> GetWithDetailsAsync(int id)
    {
        return await Db.MedicalRecords.Include(r => r.Patient).ThenInclude(p => p!.User)
            .Include(r => r.Doctor).ThenInclude(d => d!.User)
            .Include(r => r.Documents).Include(r => r.Prescriptions).ThenInclude(p => p.Items)
            .FirstOrDefaultAsync(r => r.Id == id);
    }

    public async Task<List<MedicalRecord>> GetForPatientAsync(int patientId)
    {
        return await Db.MedicalRecords.Include(r => r.Doctor).ThenInclude(d => d!.User)
            .Include(r => r.Doctor).ThenInclude(d => d!.Specialization)
            .Include(r => r.Documents).Include(r => r.Prescriptions)
            .Where(r => r.PatientId == patientId).OrderByDescending(r => r.CreatedAt).ToListAsync();
    }

    public async Task<List<MedicalRecord>> GetForDoctorAsync(int doctorId)
    {
        return await Db.MedicalRecords.Include(r => r.Patient).ThenInclude(p => p!.User)
            .Include(r => r.Documents).Include(r => r.Prescriptions)
            .Where(r => r.DoctorId == doctorId).OrderByDescending(r => r.CreatedAt).ToListAsync();
    }
}
