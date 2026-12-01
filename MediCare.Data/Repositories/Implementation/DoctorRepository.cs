using MediCare.Data.Entities;
using MediCare.Data.Repositories.Interface;
using Microsoft.EntityFrameworkCore;

namespace MediCare.Data.Repositories.Implementation;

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
