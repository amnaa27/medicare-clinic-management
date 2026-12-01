using Microsoft.AspNetCore.Identity;

namespace MediCare.Data.Entities;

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
