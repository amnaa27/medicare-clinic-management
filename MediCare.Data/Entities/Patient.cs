using Microsoft.AspNetCore.Identity;

namespace MediCare.Data.Entities;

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
