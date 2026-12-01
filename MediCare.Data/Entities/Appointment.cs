using Microsoft.AspNetCore.Identity;

namespace MediCare.Data.Entities;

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
