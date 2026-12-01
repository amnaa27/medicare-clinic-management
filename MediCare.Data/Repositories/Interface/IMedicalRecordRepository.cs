using MediCare.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace MediCare.Data.Repositories.Interface;

public interface IMedicalRecordRepository : IRepository<MedicalRecord>
{
    Task<MedicalRecord?> GetWithDetailsAsync(int id);
    Task<List<MedicalRecord>> GetForPatientAsync(int patientId);
    Task<List<MedicalRecord>> GetForDoctorAsync(int doctorId);
}
