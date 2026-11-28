using System.Globalization;
using MediCare.Data.Entities;
using MediCare.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace MediCare.Web.Controllers;

[Authorize(Roles = Roles.Doctor)]
public class DoctorPanelController : Controller
{
    private readonly IDoctorService _doctorService;
    private readonly IAppointmentService _appointmentService;
    private readonly IMedicalService _medicalService;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IWebHostEnvironment _env;

    public DoctorPanelController(IDoctorService doctorService, IAppointmentService appointmentService, IMedicalService medicalService,
        UserManager<ApplicationUser> userManager, IWebHostEnvironment env)
    {
        _doctorService = doctorService;
        _appointmentService = appointmentService;
        _medicalService = medicalService;
        _userManager = userManager;
        _env = env;
    }

    private async Task<Doctor> GetCurrentDoctor()
    {
        var doctor = await _doctorService.GetByUserIdAsync(_userManager.GetUserId(User)!);
        return doctor!;
    }

    // ---------- schedule (dashboard) ----------
    public async Task<IActionResult> Index()
    {
        var doctor = await GetCurrentDoctor();

        ViewBag.Doctor = doctor;
        ViewBag.Pending = await _appointmentService.GetPendingForDoctorAsync(doctor.Id, true);
        ViewBag.Today = await _appointmentService.GetTodayForDoctorAsync(doctor.Id);
        ViewBag.Upcoming = await _appointmentService.GetUpcomingForDoctorAsync(doctor.Id, 8);
        return View();
    }

    // ---------- requests ----------
    public async Task<IActionResult> Requests()
    {
        var doctor = await GetCurrentDoctor();
        return View(await _appointmentService.GetPendingForDoctorAsync(doctor.Id, false));
    }

    [HttpPost]
    public async Task<IActionResult> Confirm(int id, string? returnTo)
    {
        var doctor = await GetCurrentDoctor();
        var result = await _appointmentService.SetStatusAsync(id, doctor.Id, AppointmentStatus.Confirmed);
        if (!result.Ok) TempData["Error"] = result.Error;
        return RedirectToAction(returnTo == "Requests" ? "Requests" : "Index");
    }

    [HttpPost]
    public async Task<IActionResult> Reject(int id, string? returnTo)
    {
        var doctor = await GetCurrentDoctor();
        var result = await _appointmentService.SetStatusAsync(id, doctor.Id, AppointmentStatus.Rejected);
        if (!result.Ok) TempData["Error"] = result.Error;
        return RedirectToAction(returnTo == "Requests" ? "Requests" : "Index");
    }

    // ---------- calendar (FullCalendar: week, day and list views) ----------
    public IActionResult Calendar()
    {
        return View();
    }

    [HttpGet]
    public async Task<IActionResult> Events()
    {
        var doctor = await GetCurrentDoctor();
        var events = await _appointmentService.GetCalendarEventsAsync(doctor.Id);
        return Json(events);
    }

    // ---------- patients ----------
    public async Task<IActionResult> Patients()
    {
        var doctor = await GetCurrentDoctor();
        var patients = await _medicalService.GetPatientsOfDoctorAsync(doctor.Id);
        return View(patients);
    }

    // quick patient info (used by the dashboard with javascript)
    [HttpGet]
    public async Task<IActionResult> PatientInfo(int id)
    {
        var doctor = await GetCurrentDoctor();
        var mine = await _medicalService.GetPatientsOfDoctorAsync(doctor.Id);
        var patient = mine.FirstOrDefault(p => p.Id == id);
        if (patient == null) return NotFound();

        var records = await _medicalService.GetRecordsForPatientAsync(id);
        int age = patient.DateOfBirth == null ? 0 : DateTime.Today.Year - patient.DateOfBirth.Value.Year;
        return Json(new
        {
            id = patient.Id,
            name = patient.User!.FullName,
            age,
            bloodType = patient.BloodType,
            allergies = patient.Allergies,
            history = patient.MedicalHistory,
            lastVisit = records.Count > 0 ? records[0].CreatedAt.ToString("d MMM yyyy") : "No visits yet"
        });
    }

    // ---------- working hours and vacations ----------
    public async Task<IActionResult> WorkingHours()
    {
        var doctor = await GetCurrentDoctor();
        ViewBag.Hours = await _doctorService.GetWorkingHoursAsync(doctor.Id);
        ViewBag.Vacations = await _doctorService.GetVacationsAsync(doctor.Id);
        return View();
    }

    [HttpPost]
    public async Task<IActionResult> WorkingHours(Dictionary<int, string> start, Dictionary<int, string> end)
    {
        var doctor = await GetCurrentDoctor();
        var hours = new Dictionary<DayOfWeek, (TimeSpan? start, TimeSpan? end)>();

        for (int day = 0; day < 7; day++)
        {
            TimeSpan? s = null;
            TimeSpan? e = null;
            if (start.ContainsKey(day) && TimeSpan.TryParse(start[day], out var st)) s = st;
            if (end.ContainsKey(day) && TimeSpan.TryParse(end[day], out var en)) e = en;
            hours[(DayOfWeek)day] = (s, e);
        }

        await _doctorService.SaveWorkingHoursAsync(doctor.Id, hours);
        TempData["Message"] = "Working hours saved";
        return RedirectToAction("WorkingHours");
    }

    [HttpPost]
    public async Task<IActionResult> AddVacation(DateTime startDate, DateTime endDate, string? reason)
    {
        var doctor = await GetCurrentDoctor();
        var error = await _doctorService.AddVacationAsync(doctor.Id, startDate, endDate, reason);
        if (error != null) TempData["Error"] = error;
        else TempData["Message"] = "Vacation added";
        return RedirectToAction("WorkingHours");
    }

    [HttpPost]
    public async Task<IActionResult> RemoveVacation(int id)
    {
        var doctor = await GetCurrentDoctor();
        await _doctorService.RemoveVacationAsync(doctor.Id, id);
        return RedirectToAction("WorkingHours");
    }

    // ---------- medical records ----------
    public async Task<IActionResult> Records()
    {
        var doctor = await GetCurrentDoctor();
        ViewBag.Appointments = await _appointmentService.GetReadyForRecordAsync(doctor.Id);
        var records = await _medicalService.GetRecordsByDoctorAsync(doctor.Id);
        return View(records);
    }

    [HttpGet]
    public async Task<IActionResult> NewRecord(int appointmentId)
    {
        var doctor = await GetCurrentDoctor();
        var appointment = await _appointmentService.GetForDoctorByIdAsync(doctor.Id, appointmentId);
        if (appointment == null) return NotFound();

        ViewBag.History = await _medicalService.GetRecordsForPatientAsync(appointment.PatientId);
        return View(appointment);
    }

    [HttpPost]
    public async Task<IActionResult> NewRecord(int appointmentId, string symptoms, string diagnosis, string? treatment, List<IFormFile>? files, bool addPrescription)
    {
        var doctor = await GetCurrentDoctor();
        var appointment = await _appointmentService.GetForDoctorByIdAsync(doctor.Id, appointmentId);
        if (appointment == null) return NotFound();

        if (string.IsNullOrWhiteSpace(symptoms) || string.IsNullOrWhiteSpace(diagnosis))
        {
            TempData["Error"] = "Symptoms and diagnosis are required";
            return RedirectToAction("NewRecord", new { appointmentId });
        }

        var record = await _medicalService.CreateRecordAsync(doctor.Id, appointment.PatientId, appointmentId, symptoms, diagnosis, treatment ?? "");

        // upload x-rays / test results
        if (files != null)
        {
            var allowed = new[] { ".jpg", ".jpeg", ".png", ".pdf" };
            var folder = Path.Combine(_env.ContentRootPath, "App_Data", "uploads");
            Directory.CreateDirectory(folder);

            foreach (var file in files)
            {
                if (file.Length == 0 || file.Length > 10 * 1024 * 1024) continue;
                var ext = Path.GetExtension(file.FileName).ToLower();
                if (!allowed.Contains(ext)) continue;

                var storedName = Guid.NewGuid().ToString() + ext;
                using (var stream = new FileStream(Path.Combine(folder, storedName), FileMode.Create))
                {
                    await file.CopyToAsync(stream);
                }
                await _medicalService.AddDocumentAsync(record.Id, Path.GetFileName(file.FileName), storedName, file.Length);
            }
        }

        TempData["Message"] = "Medical record saved";
        if (addPrescription) return RedirectToAction("NewPrescription", new { recordId = record.Id });
        return RedirectToAction("Records");
    }

    // ---------- prescriptions ----------
    public async Task<IActionResult> Prescriptions()
    {
        var doctor = await GetCurrentDoctor();
        ViewBag.Records = await _medicalService.GetRecordsByDoctorAsync(doctor.Id);
        var list = await _medicalService.GetPrescriptionsByDoctorAsync(doctor.Id);
        return View(list);
    }

    [HttpGet]
    public async Task<IActionResult> NewPrescription(int recordId)
    {
        var record = await _medicalService.GetRecordAsync(recordId);
        var doctor = await GetCurrentDoctor();
        if (record == null || record.DoctorId != doctor.Id) return NotFound();
        return View(record);
    }

    [HttpPost]
    public async Task<IActionResult> NewPrescription(int recordId, string? notes, List<PrescriptionLine> lines)
    {
        var record = await _medicalService.GetRecordAsync(recordId);
        var doctor = await GetCurrentDoctor();
        if (record == null || record.DoctorId != doctor.Id) return NotFound();

        if (lines == null || !lines.Any(l => !string.IsNullOrWhiteSpace(l.Medication)))
        {
            TempData["Error"] = "Add at least one medication";
            return RedirectToAction("NewPrescription", new { recordId });
        }

        var prescription = await _medicalService.CreatePrescriptionAsync(recordId, notes, lines);
        TempData["Message"] = "Prescription created";
        return RedirectToAction("Details", "Prescriptions", new { id = prescription.Id });
    }
}
