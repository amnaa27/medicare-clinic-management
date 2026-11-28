using MediCare.Data.Entities;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace MediCare.Data;

public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options) { }

    public DbSet<Specialization> Specializations { get; set; }
    public DbSet<Doctor> Doctors { get; set; }
    public DbSet<Patient> Patients { get; set; }
    public DbSet<DoctorAvailability> Availabilities { get; set; }
    public DbSet<Vacation> Vacations { get; set; }
    public DbSet<Appointment> Appointments { get; set; }
    public DbSet<MedicalRecord> MedicalRecords { get; set; }
    public DbSet<MedicalDocument> MedicalDocuments { get; set; }
    public DbSet<Prescription> Prescriptions { get; set; }
    public DbSet<PrescriptionItem> PrescriptionItems { get; set; }
    public DbSet<Notification> Notifications { get; set; }
    public DbSet<ClinicSetting> ClinicSettings { get; set; }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<Doctor>().Property(d => d.ConsultationFee).HasColumnType("decimal(10,2)");

        // SQL Server does not like multiple cascade paths, so these are Restrict
        builder.Entity<Appointment>().HasOne(a => a.Doctor).WithMany(d => d.Appointments)
            .HasForeignKey(a => a.DoctorId).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<Appointment>().HasOne(a => a.Patient).WithMany(p => p.Appointments)
            .HasForeignKey(a => a.PatientId).OnDelete(DeleteBehavior.Restrict);

        // Double-booking protection at database level: one active (Pending or Confirmed = 0 or 1) appointment
        // per doctor and start time, and per patient and start time.
        builder.Entity<Appointment>().HasIndex(a => new { a.DoctorId, a.Start })
            .IsUnique().HasFilter("[Status] IN (0, 1)");
        builder.Entity<Appointment>().HasIndex(a => new { a.PatientId, a.Start })
            .IsUnique().HasFilter("[Status] IN (0, 1)");

        builder.Entity<MedicalRecord>().HasOne(m => m.Doctor).WithMany()
            .HasForeignKey(m => m.DoctorId).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<MedicalRecord>().HasOne(m => m.Patient).WithMany(p => p.Records)
            .HasForeignKey(m => m.PatientId).OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Prescription>().HasOne(p => p.Doctor).WithMany()
            .HasForeignKey(p => p.DoctorId).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<Prescription>().HasOne(p => p.Patient).WithMany()
            .HasForeignKey(p => p.PatientId).OnDelete(DeleteBehavior.Restrict);
    }
}
