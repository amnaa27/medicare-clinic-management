using MediCare.Data.Entities;
using MediCare.Data.Repositories.Interface;
using Microsoft.EntityFrameworkCore;

namespace MediCare.Data.Repositories.Implementation;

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
