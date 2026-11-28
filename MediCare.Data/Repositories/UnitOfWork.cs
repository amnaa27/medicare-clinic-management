using MediCare.Data.Entities;
using Microsoft.EntityFrameworkCore.Storage;

namespace MediCare.Data.Repositories;

// Unit of Work - all repositories share one DbContext, and SaveAsync saves everything in one go
public interface IUnitOfWork
{
    IDoctorRepository Doctors { get; }
    IPatientRepository Patients { get; }
    IAppointmentRepository Appointments { get; }
    IRepository<Specialization> Specializations { get; }
    IRepository<DoctorAvailability> Availabilities { get; }
    IRepository<Vacation> Vacations { get; }
    IMedicalRecordRepository MedicalRecords { get; }
    IRepository<MedicalDocument> MedicalDocuments { get; }
    IRepository<Prescription> Prescriptions { get; }
    IRepository<PrescriptionItem> PrescriptionItems { get; }
    IRepository<Notification> Notifications { get; }
    IRepository<ClinicSetting> ClinicSettings { get; }
    IRepository<ApplicationUser> Users { get; }

    Task<int> SaveAsync();
    Task<IDbContextTransaction> BeginTransactionAsync();
}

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
