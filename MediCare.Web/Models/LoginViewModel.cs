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

    public string Role { get; set; } = Roles.Patient;
}
