using MediCare.Services.Interface;
using Microsoft.AspNetCore.Mvc;

namespace MediCare.Web.Controllers;

public class DoctorsController : Controller
{
    private readonly IDoctorService _doctorService;

    public DoctorsController(IDoctorService doctorService)
    {
        _doctorService = doctorService;
    }

    public async Task<IActionResult> Index(int? specializationId, string? city, string? name, DayOfWeek? day)
    {
        ViewBag.Specializations = await _doctorService.SpecializationsAsync();
        ViewBag.Cities = await _doctorService.CitiesAsync();
        ViewBag.SpecializationId = specializationId;
        ViewBag.City = city;
        ViewBag.Name = name;
        ViewBag.Day = day;

        var doctors = await _doctorService.SearchAsync(specializationId, city, name, day);
        return View(doctors);
    }
}
