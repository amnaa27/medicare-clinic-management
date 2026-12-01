using Microsoft.AspNetCore.Identity;

namespace MediCare.Data.Entities;

public class Vacation
{
    public int Id { get; set; }
    public int DoctorId { get; set; }
    public Doctor? Doctor { get; set; }
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public string Reason { get; set; } = "";
}
