using Microsoft.AspNetCore.Identity;

namespace MediCare.Data.Entities;

public class AppointmentAudit
{
    public int Id { get; set; }
    public int AppointmentId { get; set; }
    public string Action { get; set; } = "";
    public string Details { get; set; } = "";
    public string ChangedBy { get; set; } = "";
    public DateTime CreatedAt { get; set; } = DateTime.Now;
}
