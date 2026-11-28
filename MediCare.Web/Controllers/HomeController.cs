using MediCare.Data.Entities;
using MediCare.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace MediCare.Web.Controllers;

public class HomeController : Controller
{
    private readonly IDoctorService _doctorService;
    private readonly IAppointmentService _appointmentService;
    private readonly IMedicalService _medicalService;
    private readonly UserManager<ApplicationUser> _userManager;

    public HomeController(IDoctorService doctorService, IAppointmentService appointmentService, IMedicalService medicalService,
        UserManager<ApplicationUser> userManager)
    {
        _doctorService = doctorService;
        _appointmentService = appointmentService;
        _medicalService = medicalService;
        _userManager = userManager;
    }

    public async Task<IActionResult> Index()
    {
        if (User.Identity != null && User.Identity.IsAuthenticated)
        {
            if (User.IsInRole(Roles.Doctor)) return RedirectToAction("Index", "DoctorPanel");
            if (User.IsInRole(Roles.Admin)) return RedirectToAction("Index", "Admin");
        }

        ViewBag.Specializations = await _doctorService.SpecializationsAsync();
        ViewBag.TopDoctors = await _doctorService.TopDoctorsAsync(4);

        // next visit for a logged in patient
        if (User.IsInRole(Roles.Patient))
        {
            var me = await _userManager.GetUserAsync(User);
            ViewBag.UserName = me?.FullName;
            var patient = await _medicalService.GetPatientByUserIdAsync(_userManager.GetUserId(User)!);
            if (patient != null)
            {
                var all = await _appointmentService.GetForPatientAsync(patient.Id);
                ViewBag.NextVisit = all.FirstOrDefault(a => a.Start > DateTime.Now
                    && (a.Status == AppointmentStatus.Confirmed || a.Status == AppointmentStatus.Pending));
            }
        }
        return View();
    }

    public IActionResult Error()
    {
        return View();
    }
}
