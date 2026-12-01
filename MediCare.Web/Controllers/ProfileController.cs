using MediCare.Data.Entities;
using MediCare.Services.Interface;
using MediCare.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace MediCare.Web.Controllers;

[Authorize(Roles = Roles.Patient)]
public class ProfileController : Controller
{
    private readonly IMedicalService _medicalService;
    private readonly IAppointmentService _appointmentService;
    private readonly UserManager<ApplicationUser> _userManager;

    public ProfileController(IMedicalService medicalService, IAppointmentService appointmentService, UserManager<ApplicationUser> userManager)
    {
        _medicalService = medicalService;
        _appointmentService = appointmentService;
        _userManager = userManager;
    }

    public async Task<IActionResult> Index()
    {
        var user = await _userManager.GetUserAsync(User);
        var patient = await _medicalService.GetPatientByUserIdAsync(user!.Id);

        var model = new ProfileViewModel();
        model.FullName = user.FullName;
        model.Phone = user.PhoneNumber;
        model.DateOfBirth = patient!.DateOfBirth;
        model.Gender = patient.Gender;
        model.BloodType = patient.BloodType;
        model.Allergies = patient.Allergies;
        model.MedicalHistory = patient.MedicalHistory;

        ViewBag.User = user;
        ViewBag.Documents = await _medicalService.GetDocumentsForPatientAsync(patient.Id);
        ViewBag.Appointments = await _appointmentService.GetForPatientAsync(patient.Id);
        ViewBag.Prescriptions = await _medicalService.GetPrescriptionsForPatientAsync(patient.Id);
        return View(model);
    }

    [HttpPost]
    public async Task<IActionResult> Update(ProfileViewModel model)
    {
        if (!ModelState.IsValid)
        {
            TempData["Error"] = "Please check the form";
            return RedirectToAction("Index");
        }

        await _medicalService.UpdateProfileAsync(_userManager.GetUserId(User)!, model.FullName, model.Phone, model.DateOfBirth,
            model.Gender, model.BloodType, model.Allergies, model.MedicalHistory);
        TempData["Message"] = "Profile updated";
        return RedirectToAction("Index");
    }

    [HttpPost]
    public async Task<IActionResult> Preferences(bool sms, bool email, bool inApp)
    {
        await _medicalService.UpdatePreferencesAsync(_userManager.GetUserId(User)!, sms, email, inApp);
        TempData["Message"] = "Notification preferences saved";
        return RedirectToAction("Index");
    }
}
