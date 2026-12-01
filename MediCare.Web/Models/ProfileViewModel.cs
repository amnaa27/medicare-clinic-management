using System.ComponentModel.DataAnnotations;
using MediCare.Data.Entities;

namespace MediCare.Web.Models;

public class ProfileViewModel
{
    [Required]
    [Display(Name = "Name")]
    public string FullName { get; set; } = "";
    public string? Phone { get; set; }
    [Display(Name = "Date of birth")]
    [DataType(DataType.Date)]
    public DateTime? DateOfBirth { get; set; }
    public string? Gender { get; set; }
    [Display(Name = "Blood type")]
    public string? BloodType { get; set; }
    public string? Allergies { get; set; }
    [Display(Name = "Medical history")]
    public string? MedicalHistory { get; set; }
}
