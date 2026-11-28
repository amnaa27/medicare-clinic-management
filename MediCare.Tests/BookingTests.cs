using Xunit;
using MediCare.Data;
using MediCare.Data.Entities;
using MediCare.Data.Repositories;
using MediCare.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace MediCare.Tests;

// does nothing, we only need the booking code to run
public class FakeNotificationService : INotificationService
{
    public List<Notification> Sent = new();

    public Task SendAsync(Notification notification)
    {
        Sent.Add(notification);
        return Task.CompletedTask;
    }
    public Task<List<Notification>> GetForUserAsync(string userId) { return Task.FromResult(new List<Notification>()); }
    public Task<int> UnreadCountAsync(string userId) { return Task.FromResult(0); }
    public Task MarkAllReadAsync(string userId) { return Task.CompletedTask; }
}

public class BookingTests
{
    private ApplicationDbContext _db;
    private AppointmentService _service;
    private FakeNotificationService _notifications;
    private Doctor _doctor;
    private Patient _patient1;
    private Patient _patient2;
    private DateTime _monday;

    public BookingTests()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning))
            .Options;
        _db = new ApplicationDbContext(options);

        _db.ClinicSettings.Add(new ClinicSetting());
        var spec = new Specialization { Name = "Cardiology" };
        _db.Specializations.Add(spec);

        var doctorUser = new ApplicationUser { Id = "d1", UserName = "doc", FullName = "Dr Test" };
        var user1 = new ApplicationUser { Id = "p1", UserName = "p1", FullName = "Patient One" };
        var user2 = new ApplicationUser { Id = "p2", UserName = "p2", FullName = "Patient Two" };
        _db.Users.AddRange(doctorUser, user1, user2);

        _doctor = new Doctor { UserId = "d1", Specialization = spec, IsApproved = true, ConsultationFee = 500 };
        _patient1 = new Patient { UserId = "p1" };
        _patient2 = new Patient { UserId = "p2" };
        _db.Doctors.Add(_doctor);
        _db.Patients.AddRange(_patient1, _patient2);
        _db.SaveChanges();

        // the doctor works on Mondays 9:00 to 12:00
        _db.Availabilities.Add(new DoctorAvailability
        {
            DoctorId = _doctor.Id,
            Day = DayOfWeek.Monday,
            StartTime = new TimeSpan(9, 0, 0),
            EndTime = new TimeSpan(12, 0, 0)
        });
        _db.SaveChanges();

        // next Monday that is in the future
        _monday = DateTime.Today.AddDays(1);
        while (_monday.DayOfWeek != DayOfWeek.Monday) _monday = _monday.AddDays(1);

        _notifications = new FakeNotificationService();
        _service = new AppointmentService(new UnitOfWork(_db), _notifications);
    }

    [Fact]
    public async Task FreeSlots_AreInsideWorkingHours()
    {
        var slots = await _service.GetFreeSlotsAsync(_doctor.Id, _monday, _monday);

        Assert.NotEmpty(slots);
        Assert.All(slots, s => Assert.InRange(s.TimeOfDay, new TimeSpan(9, 0, 0), new TimeSpan(11, 59, 0)));
    }

    [Fact]
    public async Task Book_FreeSlot_Works()
    {
        var result = await _service.BookAsync(_patient1.Id, _doctor.Id, _monday.AddHours(9), AppointmentType.CheckUp, null);

        Assert.True(result.Ok);
        Assert.Equal(1, _db.Appointments.Count());
        Assert.Single(_notifications.Sent);
    }

    [Fact]
    public async Task Book_SameSlotTwice_IsRejected()
    {
        var first = await _service.BookAsync(_patient1.Id, _doctor.Id, _monday.AddHours(10), AppointmentType.CheckUp, null);
        var second = await _service.BookAsync(_patient2.Id, _doctor.Id, _monday.AddHours(10), AppointmentType.CheckUp, null);

        Assert.True(first.Ok);
        Assert.False(second.Ok);
        Assert.Equal(1, _db.Appointments.Count());
    }

    [Fact]
    public async Task Book_OutsideWorkingHours_IsRejected()
    {
        var result = await _service.BookAsync(_patient1.Id, _doctor.Id, _monday.AddHours(15), AppointmentType.CheckUp, null);

        Assert.False(result.Ok);
    }

    [Fact]
    public async Task Book_UnapprovedDoctor_IsRejected()
    {
        _doctor.IsApproved = false;
        _db.SaveChanges();

        var result = await _service.BookAsync(_patient1.Id, _doctor.Id, _monday.AddHours(9), AppointmentType.CheckUp, null);

        Assert.False(result.Ok);
    }

    [Fact]
    public async Task Book_OnVacationDay_IsRejected()
    {
        _db.Vacations.Add(new Vacation { DoctorId = _doctor.Id, StartDate = _monday, EndDate = _monday, Reason = "Trip" });
        _db.SaveChanges();

        var result = await _service.BookAsync(_patient1.Id, _doctor.Id, _monday.AddHours(9), AppointmentType.CheckUp, null);

        Assert.False(result.Ok);
    }

    [Fact]
    public async Task Cancel_FreesTheSlot()
    {
        var booked = await _service.BookAsync(_patient1.Id, _doctor.Id, _monday.AddHours(9), AppointmentType.CheckUp, null);
        await _service.CancelAsync(booked.Appointment!.Id, _patient1.Id);

        var again = await _service.BookAsync(_patient2.Id, _doctor.Id, _monday.AddHours(9), AppointmentType.CheckUp, null);

        Assert.True(again.Ok);
    }

    [Fact]
    public async Task Cancel_SomeoneElsesAppointment_IsRejected()
    {
        var booked = await _service.BookAsync(_patient1.Id, _doctor.Id, _monday.AddHours(9), AppointmentType.CheckUp, null);

        var result = await _service.CancelAsync(booked.Appointment!.Id, _patient2.Id);

        Assert.False(result.Ok);
    }

    [Fact]
    public async Task Reschedule_ToTakenSlot_IsRejected()
    {
        await _service.BookAsync(_patient2.Id, _doctor.Id, _monday.AddHours(10), AppointmentType.CheckUp, null);
        var mine = await _service.BookAsync(_patient1.Id, _doctor.Id, _monday.AddHours(9), AppointmentType.CheckUp, null);

        var result = await _service.RescheduleAsync(mine.Appointment!.Id, _patient1.Id, _monday.AddHours(10));

        Assert.False(result.Ok);
    }

    [Fact]
    public async Task Reschedule_ToFreeSlot_Works()
    {
        var mine = await _service.BookAsync(_patient1.Id, _doctor.Id, _monday.AddHours(9), AppointmentType.CheckUp, null);

        var result = await _service.RescheduleAsync(mine.Appointment!.Id, _patient1.Id, _monday.AddHours(11));

        Assert.True(result.Ok);
        Assert.Equal(_monday.AddHours(11), result.Appointment!.Start);
    }

    [Fact]
    public async Task Complete_PendingAppointment_IsRejected()
    {
        var booked = await _service.BookAsync(_patient1.Id, _doctor.Id, _monday.AddHours(9), AppointmentType.CheckUp, null);

        var result = await _service.CompleteAsync(booked.Appointment!.Id, _doctor.Id);

        Assert.False(result.Ok);
    }

    [Fact]
    public async Task Complete_ConfirmedAppointment_Works()
    {
        var booked = await _service.BookAsync(_patient1.Id, _doctor.Id, _monday.AddHours(9), AppointmentType.CheckUp, null);
        await _service.SetStatusAsync(booked.Appointment!.Id, _doctor.Id, AppointmentStatus.Confirmed);

        var result = await _service.CompleteAsync(booked.Appointment!.Id, _doctor.Id);

        Assert.True(result.Ok);
        Assert.Equal(AppointmentStatus.Completed, result.Appointment!.Status);
    }

    [Fact]
    public void Appointment_HasUniqueIndex_OnDoctorAndStart()
    {
        // the real double-booking protection lives in the database (the in-memory test database cannot enforce it)
        var entity = _db.Model.FindEntityType(typeof(Appointment))!;
        var hasIndex = entity.GetIndexes().Any(i => i.IsUnique
            && i.Properties.Select(p => p.Name).SequenceEqual(new[] { "DoctorId", "Start" }));

        Assert.True(hasIndex);
    }
}
