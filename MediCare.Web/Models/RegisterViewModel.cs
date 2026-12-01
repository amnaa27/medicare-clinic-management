using System.ComponentModel.DataAnnotations;
using MediCare.Data.Entities;

namespace MediCare.Web.Models;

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

    public string Role { get; set; } = Roles.Patient;

    public string VerifyChannel { get; set; } = "Email";

    public int? SpecializationId { get; set; }
    public string? LicenseNumber { get; set; }
    public string? City { get; set; }
    public decimal? Fee { get; set; }
}
