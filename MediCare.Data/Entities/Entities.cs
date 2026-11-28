using Microsoft.AspNetCore.Identity;

namespace MediCare.Data.Entities;

public static class Roles
{
    public const string Patient = "Patient";
    public const string Doctor = "Doctor";
    public const string Admin = "Admin";
}

public enum AppointmentStatus { Pending, Confirmed, Rejected, Cancelled, Completed }

public enum AppointmentType { CheckUp, FollowUp, Consultation }

public class ApplicationUser : IdentityUser
{
    public string FullName { get; set; } = "";
    public bool IsSuspended { get; set; }

    // notification preferences
    public bool NotifySms { get; set; } = true;
    public bool NotifyEmail { get; set; } = true;
    public bool NotifyInApp { get; set; } = true;
}

public class Specialization
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string Icon { get; set; } = "";
    public List<Doctor> Doctors { get; set; } = new();
}

public class Doctor
{
    public int Id { get; set; }
    public string UserId { get; set; } = "";
    public ApplicationUser? User { get; set; }
    public int SpecializationId { get; set; }
    public Specialization? Specialization { get; set; }
    public decimal ConsultationFee { get; set; }
    public string City { get; set; } = "";
    public string Bio { get; set; } = "";
    public string? ProfileImage { get; set; }
    public string LicenseNumber { get; set; } = "";
    public bool IsApproved { get; set; }
    public List<DoctorAvailability> Availability { get; set; } = new();
    public List<Vacation> Vacations { get; set; } = new();
    public List<Appointment> Appointments { get; set; } = new();
}

public class Patient
{
    public int Id { get; set; }
    public string UserId { get; set; } = "";
    public ApplicationUser? User { get; set; }
    public DateTime? DateOfBirth { get; set; }
    public string Gender { get; set; } = "";
    public string BloodType { get; set; } = "";
    public string Allergies { get; set; } = "";
    public string MedicalHistory { get; set; } = "";
    public List<Appointment> Appointments { get; set; } = new();
    public List<MedicalRecord> Records { get; set; } = new();
}

public class DoctorAvailability
{
    public int Id { get; set; }
    public int DoctorId { get; set; }
    public Doctor? Doctor { get; set; }
    public DayOfWeek Day { get; set; }
    public TimeSpan StartTime { get; set; }
    public TimeSpan EndTime { get; set; }
}

public class Vacation
{
    public int Id { get; set; }
    public int DoctorId { get; set; }
    public Doctor? Doctor { get; set; }
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public string Reason { get; set; } = "";
}

public class Appointment
{
    public int Id { get; set; }
    public int DoctorId { get; set; }
    public Doctor? Doctor { get; set; }
    public int PatientId { get; set; }
    public Patient? Patient { get; set; }
    public DateTime Start { get; set; }
    public DateTime End { get; set; }
    public AppointmentStatus Status { get; set; } = AppointmentStatus.Pending;
    public AppointmentType Type { get; set; } = AppointmentType.CheckUp;
    public string Notes { get; set; } = "";
    public bool ReminderSent { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.Now;
}

public class MedicalRecord
{
    public int Id { get; set; }
    public int PatientId { get; set; }
    public Patient? Patient { get; set; }
    public int DoctorId { get; set; }
    public Doctor? Doctor { get; set; }
    public int? AppointmentId { get; set; }
    public string Symptoms { get; set; } = "";
    public string Diagnosis { get; set; } = "";
    public string TreatmentNotes { get; set; } = "";
    public DateTime CreatedAt { get; set; } = DateTime.Now;
    public List<MedicalDocument> Documents { get; set; } = new();
    public List<Prescription> Prescriptions { get; set; } = new();
}

public class MedicalDocument
{
    public int Id { get; set; }
    public int MedicalRecordId { get; set; }
    public MedicalRecord? MedicalRecord { get; set; }
    public string FileName { get; set; } = "";
    public string StoredName { get; set; } = "";
    public long Size { get; set; }
    public DateTime UploadedAt { get; set; } = DateTime.Now;
}

public class Prescription
{
    public int Id { get; set; }
    public int MedicalRecordId { get; set; }
    public MedicalRecord? MedicalRecord { get; set; }
    public int DoctorId { get; set; }
    public Doctor? Doctor { get; set; }
    public int PatientId { get; set; }
    public Patient? Patient { get; set; }
    public DateTime Date { get; set; } = DateTime.Now;
    public string Notes { get; set; } = "";
    public List<PrescriptionItem> Items { get; set; } = new();
}

public class PrescriptionItem
{
    public int Id { get; set; }
    public int PrescriptionId { get; set; }
    public Prescription? Prescription { get; set; }
    public string Medication { get; set; } = "";
    public string Dose { get; set; } = "";
    public string Frequency { get; set; } = "";
    public string Duration { get; set; } = "";
}

public class Notification
{
    public int Id { get; set; }
    public string UserId { get; set; } = "";
    public string Title { get; set; } = "";
    public string Message { get; set; } = "";
    public string Kind { get; set; } = "info";
    public bool IsRead { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.Now;
}

public class ClinicSetting
{
    public int Id { get; set; }
    public string ClinicName { get; set; } = "MediCare Clinic";
    public string Address { get; set; } = "Nasr City, Cairo";
    public int AppointmentMinutes { get; set; } = 30;
    public int ReminderHours { get; set; } = 24;
}
