using Microsoft.AspNetCore.Identity;

namespace MediCare.Data.Entities;

public class Specialization
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string Icon { get; set; } = "";
    public List<Doctor> Doctors { get; set; } = new();
}
