using Microsoft.AspNetCore.Identity;

namespace MediCare.Data.Entities;

public class ClinicSetting
{
    public int Id { get; set; }
    public string ClinicName { get; set; } = "MediCare Clinic";
    public string Address { get; set; } = "Nasr City, Cairo";
    public int AppointmentMinutes { get; set; } = 30;
    public int ReminderHours { get; set; } = 24;
}
