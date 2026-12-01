using Microsoft.AspNetCore.Identity;

namespace MediCare.Data.Entities;

public class ApplicationUser : IdentityUser
{
    public string FullName { get; set; } = "";
    public bool IsSuspended { get; set; }

    public bool NotifySms { get; set; } = true;
    public bool NotifyEmail { get; set; } = true;
    public bool NotifyInApp { get; set; } = true;
}
