using System.ComponentModel.DataAnnotations;
using MediCare.Data.Entities;

namespace MediCare.Web.Models;

public class VerifyViewModel
{
    public string UserId { get; set; } = "";

    public string Channel { get; set; } = "Email";

    [Required(ErrorMessage = "Please enter the code")]
    public string Code { get; set; } = "";
}
