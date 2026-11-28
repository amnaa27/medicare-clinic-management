using MediCare.Data.Entities;
using MediCare.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace MediCare.Web.Controllers;

// medical history for the patient, plus downloading the uploaded documents
[Authorize]
public class RecordsController : Controller
{
    private readonly IMedicalService _medicalService;
    private readonly IDoctorService _doctorService;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IWebHostEnvironment _env;

    public RecordsController(IMedicalService medicalService, IDoctorService doctorService, UserManager<ApplicationUser> userManager, IWebHostEnvironment env)
    {
        _medicalService = medicalService;
        _doctorService = doctorService;
        _userManager = userManager;
        _env = env;
    }

    [Authorize(Roles = Roles.Patient)]
    public async Task<IActionResult> Index()
    {
        var patient = await _medicalService.GetPatientByUserIdAsync(_userManager.GetUserId(User)!);
        ViewBag.Patient = patient;
        ViewBag.Prescriptions = await _medicalService.GetPrescriptionsForPatientAsync(patient!.Id);
        var records = await _medicalService.GetRecordsForPatientAsync(patient.Id);
        return View(records);
    }

    public async Task<IActionResult> Download(int id)
    {
        var doc = await _medicalService.GetDocumentAsync(id);
        if (doc == null) return NotFound();

        // only the patient or the doctor of this record can download
        var userId = _userManager.GetUserId(User)!;
        var record = await _medicalService.GetRecordAsync(doc.MedicalRecordId);
        bool allowed = record!.Patient!.UserId == userId || record.Doctor!.UserId == userId;
        if (!allowed) return Forbid();

        var path = Path.Combine(_env.ContentRootPath, "App_Data", "uploads", doc.StoredName);
        if (!System.IO.File.Exists(path)) return NotFound();
        return PhysicalFile(path, "application/octet-stream", doc.FileName);
    }
}
