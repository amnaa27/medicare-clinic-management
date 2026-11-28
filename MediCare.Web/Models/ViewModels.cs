using System.ComponentModel.DataAnnotations;
using MediCare.Data.Entities;

namespace MediCare.Web.Models;

public class LoginViewModel
{
    [Required(ErrorMessage = "Please enter your email")]
    [EmailAddress]
    public string Email { get; set; } = "";

    [Required(ErrorMessage = "Please enter your password")]
    [DataType(DataType.Password)]
    public string Password { get; set; } = "";
}

public class RegisterViewModel
{
    [Required(ErrorMessage = "Name is required")]
    [Display(Name = "Full name")]
    public string FullName { get; set; } = "";

    [Required(ErrorMessage = "Email is required")]
    [EmailAddress]
    public string Email { get; set; } = "";

    [Phone]
    public string? Phone { get; set; }

    [Required(ErrorMessage = "Password is required")]
    [DataType(DataType.Password)]
    [MinLength(8, ErrorMessage = "At least 8 characters, with a capital letter, a small letter and a number")]
    public string Password { get; set; } = "";

    [DataType(DataType.Password)]
    [Compare("Password", ErrorMessage = "Passwords do not match")]
    [Display(Name = "Confirm password")]
    public string ConfirmPassword { get; set; } = "";

    // Patient or Doctor
    public string Role { get; set; } = Roles.Patient;

    // doctor only
    public int? SpecializationId { get; set; }
    public string? LicenseNumber { get; set; }
    public string? City { get; set; }
    public decimal? Fee { get; set; }
}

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
