using MediCare.Data.Entities;
using MediCare.Data.Repositories.Interface;
using Microsoft.EntityFrameworkCore.Storage;

namespace MediCare.Data.Repositories.UnitOfWork.UnitOfWork;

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
    IRepository<AppointmentAudit> AppointmentAudits { get; }
    IRepository<ClinicSetting> ClinicSettings { get; }
    IRepository<ApplicationUser> Users { get; }

    Task<int> SaveAsync();
    Task<IDbContextTransaction> BeginTransactionAsync();
}
