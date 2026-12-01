using MediCare.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace MediCare.Data.Repositories.Interface;

public interface IAppointmentRepository : IRepository<Appointment>
{
    Task<Appointment?> GetWithDetailsAsync(int id);
    Task<List<Appointment>> GetForPatientAsync(int patientId);
    Task<List<Appointment>> GetForDoctorAsync(int doctorId);
    Task<List<DateTime>> GetTakenStartsAsync(int doctorId, DateTime from, DateTime to);
    Task<bool> PatientBusyAsync(int patientId, DateTime start, int? ignoreId);
}
