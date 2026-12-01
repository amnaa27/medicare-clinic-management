using MediCare.Data.Entities;
using MediCare.Data.Repositories.Interface;
using Microsoft.EntityFrameworkCore;

namespace MediCare.Data.Repositories.Implementation;

public class PatientRepository : Repository<Patient>, IPatientRepository
{
    public PatientRepository(ApplicationDbContext db) : base(db) { }

    public async Task<Patient?> GetByUserIdAsync(string userId)
    {
        return await Db.Patients.Include(p => p.User).FirstOrDefaultAsync(p => p.UserId == userId);
    }
}
