using MediCare.Data.Entities;
using MediCare.Services.Interface;
using MediCare.Web.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace MediCare.Web.Controllers;

public class AccountController : Controller
{
    private const string CodePurpose = "MediCareVerify";

    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly IDoctorService _doctorService;
    private readonly IMedicalService _medicalService;
    private readonly ISmsSender _sms;
    private readonly IEmailSender _email;
    private readonly IConfiguration _config;

    public AccountController(UserManager<ApplicationUser> userManager, SignInManager<ApplicationUser> signInManager,
        IDoctorService doctorService, IMedicalService medicalService,
        ISmsSender sms, IEmailSender email, IConfiguration config)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _doctorService = doctorService;
        _medicalService = medicalService;
        _sms = sms;
        _email = email;
        _config = config;
    }

    [HttpGet]
    public IActionResult Login(string? role)
    {
        var model = new LoginViewModel();
        if (role == Roles.Doctor || role == Roles.Admin) model.Role = role;
        return View(model);
    }

    [HttpPost]
    public async Task<IActionResult> Login(LoginViewModel model)
    {
        if (model.Role != Roles.Doctor && model.Role != Roles.Admin) model.Role = Roles.Patient;
        if (!ModelState.IsValid) return View(model);

        const string badLogin = "Wrong email or password, or the account is suspended";

        var user = await _userManager.FindByEmailAsync(model.Email);
        if (user == null || user.IsSuspended || !await _userManager.CheckPasswordAsync(user, model.Password))
        {
            ModelState.AddModelError("", badLogin);
            return View(model);
        }

        if (!await _userManager.IsInRoleAsync(user, model.Role))
        {
            ModelState.AddModelError("", "This account is not a " + model.Role + " account. Please choose the correct tab above.");
            return View(model);
        }

        if (!user.EmailConfirmed && !user.PhoneNumberConfirmed)
        {
            await SendCodeAsync(user, "Email");
            TempData["Message"] = "Please verify your account first. We sent you a code by email.";
            return RedirectToAction("Verify", new { userId = user.Id, channel = "Email" });
        }

        if (model.Role == Roles.Doctor)
        {
            var doctor = await _doctorService.GetByUserIdAsync(user.Id);
            if (doctor == null || !doctor.IsApproved)
            {
                ModelState.AddModelError("", "Your doctor account is waiting for the admin's approval. You can log in after it is approved.");
                return View(model);
            }
        }

        await _signInManager.SignInAsync(user, true);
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

        if (model.Role == Roles.Doctor)
        {
            if (model.SpecializationId == null) ModelState.AddModelError("SpecializationId", "Choose a specialization");
            if (string.IsNullOrWhiteSpace(model.LicenseNumber)) ModelState.AddModelError("LicenseNumber", "License number is required");
        }

        var channel = NormalizeChannel(model.VerifyChannel);
        if (channel == "Sms" && string.IsNullOrWhiteSpace(model.Phone))
        {
            ModelState.AddModelError("Phone", "Enter your phone number to get the code by SMS");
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
        }
        else
        {
            await _userManager.AddToRoleAsync(user, Roles.Patient);
            await _medicalService.CreatePatientProfileAsync(user.Id);
        }

        await SendCodeAsync(user, channel);
        TempData["Message"] = channel == "Sms" ? "We sent a code to your phone." : "We sent a code to your email.";
        return RedirectToAction("Verify", new { userId = user.Id, channel });
    }

    [HttpGet]
    public async Task<IActionResult> Verify(string userId, string channel = "Email")
    {
        var user = await _userManager.FindByIdAsync(userId ?? "");
        if (user == null) return RedirectToAction("Login");

        channel = NormalizeChannel(channel);
        FillVerifyInfo(user, channel);
        return View(new VerifyViewModel { UserId = user.Id, Channel = channel });
    }

    [HttpPost]
    public async Task<IActionResult> Verify(VerifyViewModel model)
    {
        var user = await _userManager.FindByIdAsync(model.UserId ?? "");
        if (user == null) return RedirectToAction("Login");

        model.Channel = NormalizeChannel(model.Channel);
        if (!ModelState.IsValid)
        {
            FillVerifyInfo(user, model.Channel);
            return View(model);
        }

        if (!await CheckCodeAsync(user, model.Channel, model.Code))
        {
            ModelState.AddModelError("Code", "Wrong or expired code. Try again or ask for a new one.");
            FillVerifyInfo(user, model.Channel);
            return View(model);
        }

        if (model.Channel == "Sms") user.PhoneNumberConfirmed = true;
        else user.EmailConfirmed = true;
        await _userManager.UpdateAsync(user);

        if (await _userManager.IsInRoleAsync(user, Roles.Doctor))
        {
            TempData["Message"] = "Verified. An admin must approve your account before patients can see you. You can log in now.";
            return RedirectToAction("Login", new { role = Roles.Doctor });
        }

        TempData["Message"] = "Your account is verified. You can log in now.";
        return RedirectToAction("Login");
    }

    [HttpPost]
    public async Task<IActionResult> ResendCode(string userId, string channel)
    {
        var user = await _userManager.FindByIdAsync(userId ?? "");
        if (user == null) return RedirectToAction("Login");

        channel = NormalizeChannel(channel);
        var sent = await SendCodeAsync(user, channel);
        if (sent) TempData["Message"] = channel == "Sms" ? "A new code was sent to your phone." : "A new code was sent to your email.";
        else TempData["Error"] = "This account has no phone number, so we cannot send an SMS.";
        return RedirectToAction("Verify", new { userId = user.Id, channel });
    }

    [HttpPost]
    public async Task<IActionResult> Logout()
    {
        await _signInManager.SignOutAsync();
        return RedirectToAction("Index", "Home");
    }

    private static string NormalizeChannel(string? channel)
    {
        return channel == "Sms" ? "Sms" : "Email";
    }

    private async Task<bool> SendCodeAsync(ApplicationUser user, string channel)
    {
        if (channel == "Sms")
        {
            if (string.IsNullOrWhiteSpace(user.PhoneNumber)) return false;

            if (!string.IsNullOrEmpty(_config["Verification:StaticSmsCode"])) return true;

            var smsCode = await _userManager.GenerateUserTokenAsync(user, TokenOptions.DefaultPhoneProvider, CodePurpose);
            await _sms.SendAsync(user.PhoneNumber, "MediCare verification code: " + smsCode);
            return true;
        }

        var emailCode = await _userManager.GenerateUserTokenAsync(user, TokenOptions.DefaultEmailProvider, CodePurpose);
        await _email.SendAsync(user.Email!, "Your MediCare verification code",
            "Your MediCare verification code is " + emailCode + ". It is valid for a few minutes. If you did not ask for it, ignore this message.");
        return true;
    }

    private async Task<bool> CheckCodeAsync(ApplicationUser user, string channel, string code)
    {
        code = (code ?? "").Trim();
        if (channel == "Sms")
        {
            var fixedCode = _config["Verification:StaticSmsCode"];
            if (!string.IsNullOrEmpty(fixedCode) && code == fixedCode) return true;
            return await _userManager.VerifyUserTokenAsync(user, TokenOptions.DefaultPhoneProvider, CodePurpose, code);
        }
        return await _userManager.VerifyUserTokenAsync(user, TokenOptions.DefaultEmailProvider, CodePurpose, code);
    }

    private void FillVerifyInfo(ApplicationUser user, string channel)
    {
        ViewBag.Target = channel == "Sms" ? MaskPhone(user.PhoneNumber ?? "") : MaskEmail(user.Email ?? "");
        var fixedCode = _config["Verification:StaticSmsCode"];
        ViewBag.DemoCode = channel == "Sms" && !string.IsNullOrEmpty(fixedCode) ? fixedCode : null;
    }

    private static string MaskEmail(string email)
    {
        var at = email.IndexOf('@');
        if (at <= 1) return email;
        return email.Substring(0, 1) + new string('*', at - 1) + email.Substring(at);
    }

    private static string MaskPhone(string phone)
    {
        if (phone.Length <= 4) return phone;
        return new string('*', phone.Length - 4) + phone.Substring(phone.Length - 4);
    }
}
