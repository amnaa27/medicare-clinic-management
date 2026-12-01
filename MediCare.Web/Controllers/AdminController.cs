using MediCare.Data.Entities;
using MediCare.Services.Interface;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MediCare.Web.Controllers;

[Authorize(Roles = Roles.Admin)]
public class AdminController : Controller
{
    private readonly IAdminService _adminService;
    private readonly IAppointmentService _appointmentService;
    private readonly IReportService _reportService;

    private const int PageSize = 20;

    public AdminController(IAdminService adminService, IAppointmentService appointmentService, IReportService reportService)
    {
        _adminService = adminService;
        _appointmentService = appointmentService;
        _reportService = reportService;
    }

    public async Task<IActionResult> Index()
    {
        ViewBag.Counts = await _adminService.GetCountsAsync();
        ViewBag.Report = await _reportService.GetReportAsync();
        var appointments = await _adminService.GetAllAppointmentsAsync();
        return View(appointments.Take(5).ToList());
    }

    public async Task<IActionResult> Doctors()
    {
        var doctors = await _adminService.GetAllDoctorsAsync();
        return View(doctors);
    }

    [HttpPost]
    public async Task<IActionResult> Approve(int id)
    {
        await _adminService.SetDoctorApprovedAsync(id, true);
        TempData["Message"] = "Doctor approved";
        return RedirectToAction("Doctors");
    }

    [HttpPost]
    public async Task<IActionResult> Reject(int id)
    {
        await _adminService.SetDoctorApprovedAsync(id, false);
        TempData["Message"] = "Doctor is not approved";
        return RedirectToAction("Doctors");
    }

    [HttpGet]
    public async Task<IActionResult> EditDoctor(int id)
    {
        var doctor = await _adminService.GetDoctorAsync(id);
        if (doctor == null) return NotFound();
        ViewBag.Specializations = await _adminService.GetSpecializationsAsync();
        return View(doctor);
    }

    [HttpPost]
    public async Task<IActionResult> EditDoctor(int id, int specializationId, decimal fee, string? city, string? bio, string licenseNumber)
    {
        await _adminService.UpdateDoctorAsync(id, specializationId, fee, city, bio, licenseNumber);
        TempData["Message"] = "Doctor updated";
        return RedirectToAction("Doctors");
    }

    public async Task<IActionResult> Patients(int page = 1)
    {
        if (page < 1) page = 1;
        var (items, total) = await _adminService.GetPatientsPageAsync(page, PageSize);
        SetPaging(page, total);
        return View(items);
    }

    [HttpPost]
    public async Task<IActionResult> SetSuspended(int id, bool suspended)
    {
        await _adminService.SetPatientSuspendedAsync(id, suspended);
        TempData["Message"] = suspended ? "Patient suspended" : "Patient restored";
        return RedirectToAction("Patients");
    }

    public async Task<IActionResult> Appointments(int page = 1)
    {
        if (page < 1) page = 1;
        var (items, total) = await _adminService.GetAppointmentsPageAsync(page, PageSize);
        SetPaging(page, total);
        return View(items);
    }

    public async Task<IActionResult> Audit(int page = 1)
    {
        if (page < 1) page = 1;
        var (items, total) = await _adminService.GetAuditPageAsync(page, PageSize);
        SetPaging(page, total);
        return View(items);
    }

    private void SetPaging(int page, int total)
    {
        ViewBag.Page = page;
        ViewBag.TotalPages = Math.Max(1, (int)Math.Ceiling(total / (double)PageSize));
    }

    [HttpPost]
    public async Task<IActionResult> CancelAppointment(int id)
    {
        await _appointmentService.AdminCancelAsync(id);
        TempData["Message"] = "Appointment cancelled";
        return RedirectToAction("Appointments");
    }

    public async Task<IActionResult> Specializations()
    {
        var list = await _adminService.GetSpecializationsAsync();
        return View(list);
    }

    [HttpPost]
    public async Task<IActionResult> SaveSpecialization(int id, string name, string? icon)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            TempData["Error"] = "Name is required";
            return RedirectToAction("Specializations");
        }
        await _adminService.SaveSpecializationAsync(id, name, icon);
        TempData["Message"] = "Specialization saved";
        return RedirectToAction("Specializations");
    }

    [HttpPost]
    public async Task<IActionResult> DeleteSpecialization(int id)
    {
        var error = await _adminService.DeleteSpecializationAsync(id);
        if (error != null) TempData["Error"] = error;
        else TempData["Message"] = "Specialization deleted";
        return RedirectToAction("Specializations");
    }

    [HttpGet]
    public async Task<IActionResult> Settings()
    {
        var settings = await _adminService.GetSettingsAsync();
        return View(settings);
    }

    [HttpPost]
    public async Task<IActionResult> Settings(string clinicName, string? address, int appointmentMinutes, int reminderHours)
    {
        if (appointmentMinutes < 10 || appointmentMinutes > 120 || reminderHours < 1 || reminderHours > 72)
        {
            TempData["Error"] = "Appointment length must be 10-120 minutes and reminder 1-72 hours";
            return RedirectToAction("Settings");
        }
        await _adminService.SaveSettingsAsync(clinicName, address, appointmentMinutes, reminderHours);
        TempData["Message"] = "Settings saved";
        return RedirectToAction("Settings");
    }

    public async Task<IActionResult> Reports()
    {
        var data = await _reportService.GetReportAsync();
        return View(data);
    }

    public async Task<IActionResult> ExportPdf()
    {
        var data = await _reportService.GetReportAsync();
        var bytes = _reportService.ExportPdf(data);
        return File(bytes, "application/pdf", "medicare-report.pdf");
    }

    public async Task<IActionResult> ExportExcel()
    {
        var data = await _reportService.GetReportAsync();
        var bytes = _reportService.ExportExcel(data);
        return File(bytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", "medicare-report.xlsx");
    }
}
