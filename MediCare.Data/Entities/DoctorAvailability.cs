using Microsoft.AspNetCore.Identity;

namespace MediCare.Data.Entities;

public class DoctorAvailability
{
    public int Id { get; set; }
    public int DoctorId { get; set; }
    public Doctor? Doctor { get; set; }
    public DayOfWeek Day { get; set; }
    public TimeSpan StartTime { get; set; }
    public TimeSpan EndTime { get; set; }
}
