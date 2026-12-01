using Microsoft.AspNetCore.Identity;

namespace MediCare.Data.Entities;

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
