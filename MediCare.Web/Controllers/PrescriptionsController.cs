using MediCare.Data.Entities;
using MediCare.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace MediCare.Web.Controllers;

[Authorize]
public class PrescriptionsController : Controller
{
    private readonly IMedicalService _medicalService;
    private readonly IDoctorService _doctorService;
    private readonly IAdminService _adminService;
    private readonly UserManager<ApplicationUser> _userManager;

    public PrescriptionsController(IMedicalService medicalService, IDoctorService doctorService, IAdminService adminService,
        UserManager<ApplicationUser> userManager)
    {
        _medicalService = medicalService;
        _doctorService = doctorService;
        _adminService = adminService;
        _userManager = userManager;
    }

    // patient: list of my prescriptions
    [Authorize(Roles = Roles.Patient)]
    public async Task<IActionResult> Index()
    {
        var patient = await _medicalService.GetPatientByUserIdAsync(_userManager.GetUserId(User)!);
        var list = await _medicalService.GetPrescriptionsForPatientAsync(patient!.Id);
        return View(list);
    }

    // print friendly page (patient or the doctor who wrote it)
    public async Task<IActionResult> Details(int id)
    {
        var prescription = await _medicalService.GetPrescriptionAsync(id);
        if (prescription == null) return NotFound();

        var userId = _userManager.GetUserId(User)!;
        if (prescription.Patient!.UserId != userId && prescription.Doctor!.UserId != userId) return Forbid();

        ViewBag.Settings = await _adminService.GetSettingsAsync();
        var history = await _medicalService.GetPrescriptionsForPatientAsync(prescription.PatientId);
        ViewBag.PreviousCount = history.Count - 1;
        return View(prescription);
    }
}
