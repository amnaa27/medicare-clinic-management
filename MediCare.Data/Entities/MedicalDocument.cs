using Microsoft.AspNetCore.Identity;

namespace MediCare.Data.Entities;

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
