using MediCare.Data.Entities;
using MediCare.Services;
using MediCare.Web.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace MediCare.Web.Controllers;

public class AccountController : Controller
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly IDoctorService _doctorService;
    private readonly IMedicalService _medicalService;

    public AccountController(UserManager<ApplicationUser> userManager, SignInManager<ApplicationUser> signInManager,
        IDoctorService doctorService, IMedicalService medicalService)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _doctorService = doctorService;
        _medicalService = medicalService;
    }

    [HttpGet]
    public IActionResult Login()
    {
        return View(new LoginViewModel());
    }

    [HttpPost]
    public async Task<IActionResult> Login(LoginViewModel model)
    {
        if (!ModelState.IsValid) return View(model);

        var user = await _userManager.FindByEmailAsync(model.Email);
        if (user == null || user.IsSuspended)
        {
            ModelState.AddModelError("", "Wrong email or password, or the account is suspended");
            return View(model);
        }

        var result = await _signInManager.PasswordSignInAsync(user, model.Password, true, false);
        if (!result.Succeeded)
        {
            ModelState.AddModelError("", "Wrong email or password, or the account is suspended");
            return View(model);
        }

        return RedirectToAction("Index", "Home");
    }

    [HttpGet]
    public async Task<IActionResult> Register()
    {
        ViewBag.Specializations = await _doctorService.SpecializationsAsync();
        return View(new RegisterViewModel());
    }

    [HttpPost]
    public async Task<IActionResult> Register(RegisterViewModel model)
    {
        ViewBag.Specializations = await _doctorService.SpecializationsAsync();

        // extra validation for doctors
        if (model.Role == Roles.Doctor)
        {
            if (model.SpecializationId == null) ModelState.AddModelError("SpecializationId", "Choose a specialization");
            if (string.IsNullOrWhiteSpace(model.LicenseNumber)) ModelState.AddModelError("LicenseNumber", "License number is required");
        }
        if (!ModelState.IsValid) return View(model);

        var user = new ApplicationUser();
        user.UserName = model.Email;
        user.Email = model.Email;
        user.FullName = model.FullName;
        user.PhoneNumber = model.Phone;

        var result = await _userManager.CreateAsync(user, model.Password);
        if (!result.Succeeded)
        {
            foreach (var error in result.Errors) ModelState.AddModelError("", error.Description);
            return View(model);
        }

        if (model.Role == Roles.Doctor)
        {
            await _userManager.AddToRoleAsync(user, Roles.Doctor);
            await _doctorService.CreateDoctorProfileAsync(user.Id, model.SpecializationId!.Value, model.LicenseNumber!, model.City, model.Fee);
            TempData["Message"] = "Registered. An admin must approve your account before patients can see you.";
            return RedirectToAction("Login");
        }

        await _userManager.AddToRoleAsync(user, Roles.Patient);
        await _medicalService.CreatePatientProfileAsync(user.Id);
        await _signInManager.SignInAsync(user, true);
        return RedirectToAction("Index", "Home");
    }

    [HttpPost]
    public async Task<IActionResult> Logout()
    {
        await _signInManager.SignOutAsync();
        return RedirectToAction("Index", "Home");
    }
}
