using MediCare.Data.Entities;
using MediCare.Data.Repositories.Implementation;
using MediCare.Data.Repositories.Interface;
namespace MediCare.Data.Repositories.UnitOfWork.UnitOfWork; 
using Microsoft.EntityFrameworkCore.Storage;


public class UnitOfWork : IUnitOfWork
{
    private readonly ApplicationDbContext _db;

    public UnitOfWork(ApplicationDbContext db)
    {
        _db = db;
        Doctors = new DoctorRepository(db);
        Patients = new PatientRepository(db);
        Appointments = new AppointmentRepository(db);
        Specializations = new Repository<Specialization>(db);
        Availabilities = new Repository<DoctorAvailability>(db);
        Vacations = new Repository<Vacation>(db);
        MedicalRecords = new MedicalRecordRepository(db);
        MedicalDocuments = new Repository<MedicalDocument>(db);
        Prescriptions = new Repository<Prescription>(db);
        PrescriptionItems = new Repository<PrescriptionItem>(db);
        Notifications = new Repository<Notification>(db);
        AppointmentAudits = new Repository<AppointmentAudit>(db);
        ClinicSettings = new Repository<ClinicSetting>(db);
        Users = new Repository<ApplicationUser>(db);
    }

    public IDoctorRepository Doctors { get; }
    public IPatientRepository Patients { get; }
    public IAppointmentRepository Appointments { get; }
    public IRepository<Specialization> Specializations { get; }
    public IRepository<DoctorAvailability> Availabilities { get; }
    public IRepository<Vacation> Vacations { get; }
    public IMedicalRecordRepository MedicalRecords { get; }
    public IRepository<MedicalDocument> MedicalDocuments { get; }
    public IRepository<Prescription> Prescriptions { get; }
    public IRepository<PrescriptionItem> PrescriptionItems { get; }
    public IRepository<Notification> Notifications { get; }
    public IRepository<AppointmentAudit> AppointmentAudits { get; }
    public IRepository<ClinicSetting> ClinicSettings { get; }
    public IRepository<ApplicationUser> Users { get; }

    public async Task<int> SaveAsync()
    {
        return await _db.SaveChangesAsync();
    }

    public async Task<IDbContextTransaction> BeginTransactionAsync()
    {
        return await _db.Database.BeginTransactionAsync();
    }
}
