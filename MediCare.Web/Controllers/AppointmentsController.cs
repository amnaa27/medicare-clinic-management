using System.Globalization;
using MediCare.Data.Entities;
using MediCare.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace MediCare.Web.Controllers;

[Authorize(Roles = Roles.Patient)]
public class AppointmentsController : Controller
{
    private readonly IAppointmentService _appointmentService;
    private readonly IDoctorService _doctorService;
    private readonly IMedicalService _medicalService;
    private readonly UserManager<ApplicationUser> _userManager;

    public AppointmentsController(IAppointmentService appointmentService, IDoctorService doctorService,
        IMedicalService medicalService, UserManager<ApplicationUser> userManager)
    {
        _appointmentService = appointmentService;
        _doctorService = doctorService;
        _medicalService = medicalService;
        _userManager = userManager;
    }

    private async Task<Patient> GetCurrentPatient()
    {
        var patient = await _medicalService.GetPatientByUserIdAsync(_userManager.GetUserId(User)!);
        return patient!;
    }

    public async Task<IActionResult> Index()
    {
        var patient = await GetCurrentPatient();
        var list = await _appointmentService.GetForPatientAsync(patient.Id);
        return View(list);
    }

    [HttpGet]
    public async Task<IActionResult> Book(int doctorId)
    {
        var doctor = await _doctorService.GetAsync(doctorId);
        if (doctor == null || !doctor.IsApproved) return NotFound();
        return View(doctor);
    }

    // FullCalendar calls this to get the free times
    [HttpGet]
    public async Task<IActionResult> FreeSlots(int doctorId, DateTime start, DateTime end)
    {
        var slots = await _appointmentService.GetFreeSlotsAsync(doctorId, start, end);
        var events = slots.Select(s => new
        {
            title = s.ToString("HH:mm"),
            start = s.ToString("yyyy-MM-ddTHH:mm:ss"),
            slot = s.ToString("yyyy-MM-ddTHH:mm")
        });
        return Json(events);
    }

    [HttpPost]
    public async Task<IActionResult> Book(int doctorId, string slot, AppointmentType type, string? notes)
    {
        if (string.IsNullOrEmpty(slot))
        {
            TempData["Error"] = "Please choose a time first";
            return RedirectToAction("Book", new { doctorId });
        }

        var start = DateTime.ParseExact(slot, "yyyy-MM-ddTHH:mm", CultureInfo.InvariantCulture);
        var patient = await GetCurrentPatient();
        var result = await _appointmentService.BookAsync(patient.Id, doctorId, start, type, notes);

        if (!result.Ok)
        {
            TempData["Error"] = result.Error;
            return RedirectToAction("Book", new { doctorId });
        }

        TempData["Message"] = "Booking request sent. Waiting for the doctor to confirm.";
        return RedirectToAction("Index");
    }

    [HttpPost]
    public async Task<IActionResult> Cancel(int id)
    {
        var patient = await GetCurrentPatient();
        var result = await _appointmentService.CancelAsync(id, patient.Id);
        if (result.Ok) TempData["Message"] = "Appointment cancelled";
        else TempData["Error"] = result.Error;
        return RedirectToAction("Index");
    }

    [HttpGet]
    public async Task<IActionResult> Reschedule(int id)
    {
        var patient = await GetCurrentPatient();
        var all = await _appointmentService.GetForPatientAsync(patient.Id);
        var appointment = all.FirstOrDefault(a => a.Id == id);
        if (appointment == null) return NotFound();
        return View(appointment);
    }

    [HttpPost]
    public async Task<IActionResult> Reschedule(int id, string slot)
    {
        if (string.IsNullOrEmpty(slot))
        {
            TempData["Error"] = "Please choose a new time";
            return RedirectToAction("Reschedule", new { id });
        }

        var start = DateTime.ParseExact(slot, "yyyy-MM-ddTHH:mm", CultureInfo.InvariantCulture);
        var patient = await GetCurrentPatient();
        var result = await _appointmentService.RescheduleAsync(id, patient.Id, start);

        if (!result.Ok)
        {
            TempData["Error"] = result.Error;
            return RedirectToAction("Reschedule", new { id });
        }
        TempData["Message"] = "Appointment rescheduled";
        return RedirectToAction("Index");
    }
}
