using MediCare.Data.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace MediCare.Data;

public static class DbSeeder
{
    public static async Task SeedAsync(ApplicationDbContext db, UserManager<ApplicationUser> users, RoleManager<IdentityRole> roles,
        bool seedDemoData = true, string? adminEmail = null, string? adminPassword = null)
    {
        // uses migrations when the project has them, otherwise creates the tables directly
        if (db.Database.GetMigrations().Any()) await db.Database.MigrateAsync();
        else await db.Database.EnsureCreatedAsync();

        foreach (var role in new[] { Roles.Patient, Roles.Doctor, Roles.Admin })
        {
            if (!await roles.RoleExistsAsync(role)) await roles.CreateAsync(new IdentityRole(role));
        }

        if (await db.Specializations.AnyAsync()) return;

        db.ClinicSettings.Add(new ClinicSetting());

        var specs = new[]
        {
            new Specialization { Name = "Cardiology", Icon = "❤" },
            new Specialization { Name = "Dermatology", Icon = "✿" },
            new Specialization { Name = "Pediatrics", Icon = "☺" },
            new Specialization { Name = "Neurology", Icon = "✦" },
            new Specialization { Name = "Orthopedics", Icon = "✚" },
        };
        db.Specializations.AddRange(specs);
        await db.SaveChangesAsync();

        if (!seedDemoData)
        {
            // production: no demo accounts. An admin is created only if one is configured (Seed:AdminEmail / Seed:AdminPassword)
            if (!string.IsNullOrEmpty(adminEmail) && !string.IsNullOrEmpty(adminPassword))
            {
                await MakeUser(users, adminEmail, "Administrator", adminPassword, Roles.Admin);
            }
            return;
        }

        await MakeUser(users, "admin@medicare.test", "Admin", "Admin@123", Roles.Admin);

        var sara = await AddDoctor(db, users, "dr.sara@medicare.test", "Dr. Sara Hassan", specs[0].Id, 600, "Cairo", true);
        var omar = await AddDoctor(db, users, "dr.omar@medicare.test", "Dr. Omar Nabil", specs[1].Id, 450, "Giza", true);
        var mona = await AddDoctor(db, users, "dr.mona@medicare.test", "Dr. Mona Adel", specs[2].Id, 300, "Cairo", true);
        await AddDoctor(db, users, "dr.laila@medicare.test", "Dr. Laila Samir", specs[3].Id, 500, "Sohag", true);
        // these two are waiting for admin approval
        await AddDoctor(db, users, "dr.ali@medicare.test", "Dr. Ali Mansour", specs[0].Id, 550, "Cairo", false);
        await AddDoctor(db, users, "dr.dina@medicare.test", "Dr. Dina Fathy", specs[1].Id, 400, "Giza", false);

        var omniaUser = await MakeUser(users, "patient@medicare.test", "Omnia Shazly", "Patient@123", Roles.Patient);
        omniaUser.PhoneNumber = "+201000000000"; // demo number, put your own number here to test SMS
        await users.UpdateAsync(omniaUser);
        var omnia = new Patient { UserId = omniaUser.Id, Gender = "Female", BloodType = "O+", Allergies = "Penicillin, Pollen",
            MedicalHistory = "Mild asthma, Seasonal rhinitis", DateOfBirth = new DateTime(2005, 2, 2) };
        db.Patients.Add(omnia);

        var hanaUser = await MakeUser(users, "hana@medicare.test", "Hana Tarek", "Patient@123", Roles.Patient);
        var hana = new Patient { UserId = hanaUser.Id, Gender = "Female", BloodType = "A+", DateOfBirth = new DateTime(1992, 6, 10) };
        db.Patients.Add(hana);

        var samiUser = await MakeUser(users, "sami@medicare.test", "Sami Reda", "Patient@123", Roles.Patient);
        samiUser.IsSuspended = true;
        await users.UpdateAsync(samiUser);
        db.Patients.Add(new Patient { UserId = samiUser.Id, Gender = "Male", BloodType = "B+", DateOfBirth = new DateTime(1975, 1, 20) });
        await db.SaveChangesAsync();

        // some appointments so the pages are not empty
        var today = DateTime.Today;
        var past1 = new Appointment { DoctorId = sara.Id, PatientId = omnia.Id, Start = today.AddDays(-43).AddHours(11), Status = AppointmentStatus.Completed, Type = AppointmentType.CheckUp };
        var past2 = new Appointment { DoctorId = omar.Id, PatientId = omnia.Id, Start = today.AddDays(-82).AddHours(14), Status = AppointmentStatus.Completed, Type = AppointmentType.Consultation };
        var past3 = new Appointment { DoctorId = mona.Id, PatientId = hana.Id, Start = today.AddDays(-20).AddHours(10), Status = AppointmentStatus.Completed, Type = AppointmentType.CheckUp };
        var up1 = new Appointment { DoctorId = sara.Id, PatientId = omnia.Id, Start = NextWorkDay(today.AddDays(2)).AddHours(11), Status = AppointmentStatus.Confirmed, Type = AppointmentType.FollowUp };
        var up2 = new Appointment { DoctorId = sara.Id, PatientId = hana.Id, Start = NextWorkDay(today.AddDays(3)).AddHours(13), Status = AppointmentStatus.Pending, Type = AppointmentType.CheckUp };
        var up3 = new Appointment { DoctorId = omar.Id, PatientId = omnia.Id, Start = NextWorkDay(today.AddDays(6)).AddHours(14), Status = AppointmentStatus.Pending, Type = AppointmentType.Consultation };
        foreach (var a in new[] { past1, past2, past3, up1, up2, up3 })
        {
            a.End = a.Start.AddMinutes(30);
            db.Appointments.Add(a);
        }
        await db.SaveChangesAsync();

        var record = new MedicalRecord { PatientId = omnia.Id, DoctorId = sara.Id, AppointmentId = past1.Id, CreatedAt = past1.Start,
            Symptoms = "Chest tightness during exercise, mild shortness of breath.", Diagnosis = "Exercise-induced asthma",
            TreatmentNotes = "Inhaler before exercise. Follow-up in 4 weeks." };
        var record2 = new MedicalRecord { PatientId = omnia.Id, DoctorId = omar.Id, AppointmentId = past2.Id, CreatedAt = past2.Start,
            Symptoms = "Dry skin and itching.", Diagnosis = "Mild eczema", TreatmentNotes = "Moisturizer twice a day." };
        db.MedicalRecords.AddRange(record, record2);
        await db.SaveChangesAsync();

        var prescription = new Prescription { MedicalRecordId = record.Id, DoctorId = sara.Id, PatientId = omnia.Id, Date = past1.Start,
            Notes = "Come back if symptoms get worse." };
        prescription.Items.Add(new PrescriptionItem { Medication = "Salbutamol inhaler", Dose = "2 puffs", Frequency = "Before exercise", Duration = "3 months" });
        prescription.Items.Add(new PrescriptionItem { Medication = "Vitamin D3", Dose = "1000 IU", Frequency = "Once weekly", Duration = "3 months" });
        db.Prescriptions.Add(prescription);

        db.Vacations.Add(new Vacation { DoctorId = sara.Id, StartDate = today.AddDays(30), EndDate = today.AddDays(34), Reason = "Winter break" });

        db.Notifications.Add(new Notification { UserId = omniaUser.Id, Title = "Appointment confirmed",
            Message = "Dr. Sara Hassan confirmed your appointment.", Kind = "confirmed" });
        await db.SaveChangesAsync();
    }

    private static DateTime NextWorkDay(DateTime date)
    {
        // clinic is closed on Fridays and Saturdays in the demo data
        while (date.DayOfWeek == DayOfWeek.Friday || date.DayOfWeek == DayOfWeek.Saturday)
        {
            date = date.AddDays(1);
        }
        return date.Date;
    }

    private static async Task<Doctor> AddDoctor(ApplicationDbContext db, UserManager<ApplicationUser> users, string email, string name,
        int specId, decimal fee, string city, bool approved)
    {
        var user = await MakeUser(users, email, name, "Doctor@123", Roles.Doctor);
        var doctor = new Doctor();
        doctor.UserId = user.Id;
        doctor.SpecializationId = specId;
        doctor.ConsultationFee = fee;
        doctor.City = city;
        doctor.IsApproved = approved;
        doctor.Bio = "Experienced doctor with more than 10 years of practice.";
        doctor.LicenseNumber = "EG-" + new Random().Next(10000, 99999);
        db.Doctors.Add(doctor);
        await db.SaveChangesAsync();

        // works sunday to thursday, 9 to 4
        DayOfWeek[] days = { DayOfWeek.Sunday, DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday };
        foreach (var day in days)
        {
            db.Availabilities.Add(new DoctorAvailability { DoctorId = doctor.Id, Day = day, StartTime = TimeSpan.FromHours(9), EndTime = TimeSpan.FromHours(16) });
        }
        await db.SaveChangesAsync();
        return doctor;
    }

    private static async Task<ApplicationUser> MakeUser(UserManager<ApplicationUser> users, string email, string name, string password, string role)
    {
        var user = new ApplicationUser { UserName = email, Email = email, FullName = name, EmailConfirmed = true };
        var result = await users.CreateAsync(user, password);
        if (!result.Succeeded)
        {
            throw new Exception(string.Join(", ", result.Errors.Select(e => e.Description)));
        }
        await users.AddToRoleAsync(user, role);
        return user;
    }
}
