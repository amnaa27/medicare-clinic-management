using MediCare.Data.Entities;
using MediCare.Data.Repositories.UnitOfWork.UnitOfWork;
using MediCare.Services.Interface;
using Microsoft.EntityFrameworkCore;

namespace MediCare.Services.Implementation;

public class AdminService : IAdminService
{
    private readonly IUnitOfWork _uow;

    public AdminService(IUnitOfWork uow)
    {
        _uow = uow;
    }

    public Task<List<Doctor>> GetAllDoctorsAsync()
    {
        return _uow.Doctors.Query().Include(d => d.User).Include(d => d.Specialization).OrderBy(d => d.IsApproved).ThenBy(d => d.Id).ToListAsync();
    }

    public Task<Doctor?> GetDoctorAsync(int id)
    {
        return _uow.Doctors.GetWithDetailsAsync(id);
    }

    public async Task SetDoctorApprovedAsync(int id, bool approved)
    {
        var doctor = await _uow.Doctors.GetByIdAsync(id);
        if (doctor == null) return;
        doctor.IsApproved = approved;
        await _uow.SaveAsync();
    }

    public async Task UpdateDoctorAsync(int id, int specializationId, decimal fee, string? city, string? bio, string licenseNumber)
    {
        var doctor = await _uow.Doctors.GetByIdAsync(id);
        if (doctor == null) return;
        doctor.SpecializationId = specializationId;
        doctor.ConsultationFee = fee;
        doctor.City = city ?? "";
        doctor.Bio = bio ?? "";
        doctor.LicenseNumber = licenseNumber;
        await _uow.SaveAsync();
    }

    public Task<List<Patient>> GetAllPatientsAsync()
    {
        return _uow.Patients.Query().Include(p => p.User).OrderBy(p => p.Id).ToListAsync();
    }

    public async Task SetPatientSuspendedAsync(int patientId, bool suspended)
    {
        var patient = await _uow.Patients.Query().Include(p => p.User).FirstOrDefaultAsync(p => p.Id == patientId);
        if (patient == null) return;
        patient.User!.IsSuspended = suspended;
        await _uow.SaveAsync();
    }

    public Task<List<Appointment>> GetAllAppointmentsAsync()
    {
        return _uow.Appointments.Query()
            .Include(a => a.Doctor).ThenInclude(d => d!.User)
            .Include(a => a.Patient).ThenInclude(p => p!.User)
            .OrderByDescending(a => a.Start).Take(100).ToListAsync();
    }

    public async Task<(List<Patient> Items, int Total)> GetPatientsPageAsync(int page, int pageSize)
    {
        var query = _uow.Patients.Query().Include(p => p.User).OrderBy(p => p.Id);
        var total = await query.CountAsync();
        var items = await query.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();
        return (items, total);
    }

    public async Task<(List<Appointment> Items, int Total)> GetAppointmentsPageAsync(int page, int pageSize)
    {
        var query = _uow.Appointments.Query()
            .Include(a => a.Doctor).ThenInclude(d => d!.User)
            .Include(a => a.Patient).ThenInclude(p => p!.User)
            .OrderByDescending(a => a.Start);
        var total = await query.CountAsync();
        var items = await query.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();
        return (items, total);
    }

    public async Task<(List<AppointmentAudit> Items, int Total)> GetAuditPageAsync(int page, int pageSize)
    {
        var query = _uow.AppointmentAudits.Query().OrderByDescending(a => a.CreatedAt).ThenByDescending(a => a.Id);
        var total = await query.CountAsync();
        var items = await query.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();
        return (items, total);
    }

    public Task<List<Specialization>> GetSpecializationsAsync()
    {
        return _uow.Specializations.Query().Include(s => s.Doctors).OrderBy(s => s.Name).ToListAsync();
    }

    public async Task SaveSpecializationAsync(int id, string name, string? icon)
    {
        if (id == 0)
        {
            await _uow.Specializations.AddAsync(new Specialization { Name = name, Icon = icon ?? "" });
        }
        else
        {
            var spec = await _uow.Specializations.GetByIdAsync(id);
            if (spec == null) return;
            spec.Name = name;
            spec.Icon = icon ?? "";
        }
        await _uow.SaveAsync();
    }

    public async Task<string?> DeleteSpecializationAsync(int id)
    {
        var spec = await _uow.Specializations.Query().Include(s => s.Doctors).FirstOrDefaultAsync(s => s.Id == id);
        if (spec == null) return null;
        if (spec.Doctors.Count > 0) return "You cannot delete a specialization that has doctors.";
        _uow.Specializations.Remove(spec);
        await _uow.SaveAsync();
        return null;
    }

    public async Task<ClinicSetting> GetSettingsAsync()
    {
        var settings = await _uow.ClinicSettings.Query().FirstOrDefaultAsync();
        if (settings == null)
        {
            settings = new ClinicSetting();
            await _uow.ClinicSettings.AddAsync(settings);
            await _uow.SaveAsync();
        }
        return settings;
    }

    public async Task SaveSettingsAsync(string clinicName, string? address, int minutes, int reminderHours)
    {
        var settings = await GetSettingsAsync();
        settings.ClinicName = clinicName;
        settings.Address = address ?? "";
        settings.AppointmentMinutes = minutes;
        settings.ReminderHours = reminderHours;
        await _uow.SaveAsync();
    }

    public async Task<Dictionary<string, int>> GetCountsAsync()
    {
        var counts = new Dictionary<string, int>();
        counts["Doctors"] = await _uow.Doctors.Query().CountAsync(d => d.IsApproved);
        counts["PendingDoctors"] = await _uow.Doctors.Query().CountAsync(d => !d.IsApproved);
        counts["Patients"] = await _uow.Patients.Query().CountAsync();
        counts["Appointments"] = await _uow.Appointments.Query().CountAsync();
        counts["PendingAppointments"] = await _uow.Appointments.Query().CountAsync(a => a.Status == AppointmentStatus.Pending);
        return counts;
    }
}
