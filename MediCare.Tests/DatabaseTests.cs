using Xunit;
using MediCare.Data;
using MediCare.Data.Entities;
using MediCare.Data.Repositories;
using MediCare.Services;
using Microsoft.EntityFrameworkCore;
using MediCare.Services.Implementation;
using MediCare.Data.Repositories.UnitOfWork.UnitOfWork;

namespace MediCare.Tests;

public class DatabaseTests : IDisposable
{
    private readonly string _file;
    private readonly string _connectionString;
    private int _doctorId;
    private int _patient1Id;
    private int _patient2Id;
    private DateTime _monday;

    public DatabaseTests()
    {
        _file = Path.Combine(Path.GetTempPath(), "medicare-test-" + Guid.NewGuid() + ".db");
        _connectionString = "Data Source=" + _file;

        using var db = CreateContext();
        db.Database.EnsureCreated();

        db.ClinicSettings.Add(new ClinicSetting());
        var spec = new Specialization { Name = "Cardiology" };
        db.Specializations.Add(spec);
        db.Users.AddRange(
            new ApplicationUser { Id = "d1", UserName = "doc", FullName = "Dr Test" },
            new ApplicationUser { Id = "p1", UserName = "p1", FullName = "Patient One" },
            new ApplicationUser { Id = "p2", UserName = "p2", FullName = "Patient Two" });

        var doctor = new Doctor { UserId = "d1", Specialization = spec, IsApproved = true, ConsultationFee = 500 };
        var patient1 = new Patient { UserId = "p1" };
        var patient2 = new Patient { UserId = "p2" };
        db.Doctors.Add(doctor);
        db.Patients.AddRange(patient1, patient2);
        db.SaveChanges();

        db.Availabilities.Add(new DoctorAvailability
        {
            DoctorId = doctor.Id,
            Day = DayOfWeek.Monday,
            StartTime = new TimeSpan(9, 0, 0),
            EndTime = new TimeSpan(12, 0, 0)
        });
        db.SaveChanges();

        _doctorId = doctor.Id;
        _patient1Id = patient1.Id;
        _patient2Id = patient2.Id;

        _monday = DateTime.Today.AddDays(1);
        while (_monday.DayOfWeek != DayOfWeek.Monday) _monday = _monday.AddDays(1);
    }

    private ApplicationDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlite(_connectionString).Options;
        return new ApplicationDbContext(options);
    }

    private AppointmentService CreateService(ApplicationDbContext db)
    {
        return new AppointmentService(new UnitOfWork(db), new FakeNotificationService());
    }

    private Appointment NewAppointment(int patientId, DateTime start, AppointmentStatus status)
    {
        return new Appointment
        {
            DoctorId = _doctorId,
            PatientId = patientId,
            Start = start,
            End = start.AddMinutes(30),
            Status = status
        };
    }

    [Fact]
    public async Task UniqueIndex_BlocksTwoActiveAppointments_AtTheSameTime()
    {
        var start = _monday.AddHours(9);
        using var db = CreateContext();

        db.Appointments.Add(NewAppointment(_patient1Id, start, AppointmentStatus.Pending));
        await db.SaveChangesAsync();

        db.Appointments.Add(NewAppointment(_patient2Id, start, AppointmentStatus.Pending));
        await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
    }

    [Fact]
    public async Task UniqueIndex_AllowsTheSameTime_WhenTheOldOneIsCancelled()
    {
        var start = _monday.AddHours(9);
        using var db = CreateContext();

        db.Appointments.Add(NewAppointment(_patient1Id, start, AppointmentStatus.Cancelled));
        db.Appointments.Add(NewAppointment(_patient2Id, start, AppointmentStatus.Pending));
        await db.SaveChangesAsync();

        Assert.Equal(2, await db.Appointments.CountAsync());
    }

    [Fact]
    public async Task TwoPatients_BookingTheSameSlotAtOnce_OnlyOneSucceeds()
    {
        var start = _monday.AddHours(9);

        async Task<Result> TryBook(int patientId)
        {
            try
            {
                using var db = CreateContext();
                var service = CreateService(db);
                return await service.BookAsync(patientId, _doctorId, start, AppointmentType.CheckUp, "");
            }
            catch (Exception ex)
            {
                return Result.Fail(ex.Message);
            }
        }

        var results = await Task.WhenAll(TryBook(_patient1Id), TryBook(_patient2Id));

        Assert.Equal(1, results.Count(r => r.Ok));

        using var check = CreateContext();
        var active = await check.Appointments.CountAsync(a => a.DoctorId == _doctorId && a.Start == start
            && (a.Status == AppointmentStatus.Pending || a.Status == AppointmentStatus.Confirmed));
        Assert.Equal(1, active);
    }

    [Fact]
    public async Task Booking_WritesAnAuditRow()
    {
        using var db = CreateContext();
        var result = await CreateService(db).BookAsync(_patient1Id, _doctorId, _monday.AddHours(10), AppointmentType.CheckUp, "");
        Assert.True(result.Ok);

        using var check = CreateContext();
        var audit = await check.AppointmentAudits.SingleAsync();
        Assert.Equal("Booked", audit.Action);
        Assert.Equal("Patient", audit.ChangedBy);
        Assert.Equal(result.Appointment!.Id, audit.AppointmentId);
    }

    [Fact]
    public async Task EveryChange_IsWrittenToTheAuditLog()
    {
        int id;
        using (var db = CreateContext())
        {
            var booked = await CreateService(db).BookAsync(_patient1Id, _doctorId, _monday.AddHours(9), AppointmentType.CheckUp, "");
            id = booked.Appointment!.Id;
        }
        using (var db = CreateContext())
        {
            var confirmed = await CreateService(db).SetStatusAsync(id, _doctorId, AppointmentStatus.Confirmed);
            Assert.True(confirmed.Ok);
        }
        using (var db = CreateContext())
        {
            var moved = await CreateService(db).RescheduleAsync(id, _patient1Id, _monday.AddHours(10));
            Assert.True(moved.Ok);
        }
        using (var db = CreateContext())
        {
            var cancelled = await CreateService(db).CancelAsync(id, _patient1Id);
            Assert.True(cancelled.Ok);
        }

        using var check = CreateContext();
        var actions = (await check.AppointmentAudits.Where(a => a.AppointmentId == id).OrderBy(a => a.Id).ToListAsync())
            .Select(a => a.Action).ToList();
        Assert.Equal(new List<string> { "Booked", "Confirmed", "Rescheduled", "Cancelled" }, actions);
    }

    public void Dispose()
    {
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        try { File.Delete(_file); } catch { }
    }
}
