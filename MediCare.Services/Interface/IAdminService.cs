using MediCare.Data.Entities;
using MediCare.Data.Repositories;
using Microsoft.EntityFrameworkCore;

namespace MediCare.Services.Interface;

public interface IAdminService
{
    Task<List<Doctor>> GetAllDoctorsAsync();
    Task<Doctor?> GetDoctorAsync(int id);
    Task SetDoctorApprovedAsync(int id, bool approved);
    Task UpdateDoctorAsync(int id, int specializationId, decimal fee, string? city, string? bio, string licenseNumber);
    Task<List<Patient>> GetAllPatientsAsync();
    Task SetPatientSuspendedAsync(int patientId, bool suspended);
    Task<List<Appointment>> GetAllAppointmentsAsync();
    Task<(List<Patient> Items, int Total)> GetPatientsPageAsync(int page, int pageSize);
    Task<(List<Appointment> Items, int Total)> GetAppointmentsPageAsync(int page, int pageSize);
    Task<(List<AppointmentAudit> Items, int Total)> GetAuditPageAsync(int page, int pageSize);
    Task<List<Specialization>> GetSpecializationsAsync();
    Task SaveSpecializationAsync(int id, string name, string? icon);
    Task<string?> DeleteSpecializationAsync(int id);
    Task<ClinicSetting> GetSettingsAsync();
    Task SaveSettingsAsync(string clinicName, string? address, int minutes, int reminderHours);
    Task<Dictionary<string, int>> GetCountsAsync();
}
