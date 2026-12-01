using Microsoft.AspNetCore.Identity;

namespace MediCare.Data.Entities;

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
