using MediCare.Data.Entities;
using MediCare.Data.Repositories;
using Microsoft.EntityFrameworkCore;

namespace MediCare.Services;

public class Result
{
    public bool Ok { get; set; }
    public string? Error { get; set; }
    public Appointment? Appointment { get; set; }

    public static Result Success(Appointment a) { return new Result { Ok = true, Appointment = a }; }
    public static Result Fail(string error) { return new Result { Ok = false, Error = error }; }
}

// what the doctor calendar (FullCalendar) needs
public class CalendarEvent
{
    public int Id { get; set; }
    public string Title { get; set; } = "";
    public string Start { get; set; } = "";
    public string End { get; set; } = "";
    public string Color { get; set; } = "";
}

public interface IAppointmentService
{
    Task<List<DateTime>> GetFreeSlotsAsync(int doctorId, DateTime from, DateTime to);
    Task<Result> BookAsync(int patientId, int doctorId, DateTime start, AppointmentType type, string? notes);
    Task<Result> CancelAsync(int appointmentId, int patientId);
    Task<Result> RescheduleAsync(int appointmentId, int patientId, DateTime newStart);
    Task<Result> SetStatusAsync(int appointmentId, int doctorId, AppointmentStatus status);
    Task<Result> AdminCancelAsync(int appointmentId);
    Task<Result> CompleteAsync(int appointmentId, int doctorId);
    Task<List<Appointment>> GetForPatientAsync(int patientId);
    Task<List<Appointment>> GetForDoctorAsync(int doctorId);
    Task<Appointment?> GetForDoctorByIdAsync(int doctorId, int appointmentId);
    Task<List<Appointment>> GetPendingForDoctorAsync(int doctorId, bool onlyFuture);
    Task<List<Appointment>> GetTodayForDoctorAsync(int doctorId);
    Task<List<Appointment>> GetUpcomingForDoctorAsync(int doctorId, int count);
    Task<List<Appointment>> GetReadyForRecordAsync(int doctorId);
    Task<List<CalendarEvent>> GetCalendarEventsAsync(int doctorId);
    Task SendDueRemindersAsync();
}

public class AppointmentService : IAppointmentService
{
    private readonly IUnitOfWork _uow;
    private readonly INotificationService _notifications;

    public AppointmentService(IUnitOfWork uow, INotificationService notifications)
    {
        _uow = uow;
        _notifications = notifications;
    }

    private async Task<ClinicSetting> GetSettingsAsync()
    {
        var settings = await _uow.ClinicSettings.Query().FirstOrDefaultAsync();
        return settings ?? new ClinicSetting();
    }

    // free slots between two dates, based on working hours, vacations and existing bookings
    public async Task<List<DateTime>> GetFreeSlotsAsync(int doctorId, DateTime from, DateTime to)
    {
        var settings = await GetSettingsAsync();
        var length = TimeSpan.FromMinutes(settings.AppointmentMinutes);

        var hours = await _uow.Availabilities.Query().Where(a => a.DoctorId == doctorId).ToListAsync();
        var vacations = await _uow.Vacations.Query().Where(v => v.DoctorId == doctorId).ToListAsync();
        var taken = await _uow.Appointments.GetTakenStartsAsync(doctorId, from.Date, to.Date.AddDays(1));

        var slots = new List<DateTime>();
        for (var day = from.Date; day <= to.Date; day = day.AddDays(1))
        {
            if (vacations.Any(v => day >= v.StartDate.Date && day <= v.EndDate.Date)) continue;

            foreach (var h in hours.Where(h => h.Day == day.DayOfWeek))
            {
                for (var t = day + h.StartTime; t + length <= day + h.EndTime; t = t + length)
                {
                    if (t > DateTime.Now && !taken.Contains(t)) slots.Add(t);
                }
            }
        }
        return slots.OrderBy(s => s).ToList();
    }

    // checks that the time is one of the free slots (this is the double booking check)
    private async Task<bool> IsSlotFreeAsync(int doctorId, DateTime start)
    {
        var slots = await GetFreeSlotsAsync(doctorId, start.Date, start.Date);
        return slots.Contains(start);
    }

    public async Task<Result> BookAsync(int patientId, int doctorId, DateTime start, AppointmentType type, string? notes)
    {
        await using var transaction = await _uow.BeginTransactionAsync();

        var doctor = await _uow.Doctors.GetWithDetailsAsync(doctorId);
        if (doctor == null || !doctor.IsApproved) return Result.Fail("This doctor is not available.");

        if (!await IsSlotFreeAsync(doctorId, start))
            return Result.Fail("This time is already booked or outside the doctor's hours. Please pick another time.");

        if (await _uow.Appointments.PatientBusyAsync(patientId, start, null))
            return Result.Fail("You already have another appointment at this time.");

        var patient = await _uow.Patients.Query().Include(p => p.User).FirstAsync(p => p.Id == patientId);
        var settings = await GetSettingsAsync();

        var appointment = AppointmentFactory.Create(type, doctorId, patientId, start, settings.AppointmentMinutes, notes);
        await _uow.Appointments.AddAsync(appointment);
        try
        {
            await _uow.SaveAsync();
        }
        catch (DbUpdateException)
        {
            // the unique index in the database caught a booking of the same time made at the same moment
            return Result.Fail("This time was just booked by someone else. Please pick another time.");
        }
        await transaction.CommitAsync();

        // tell the doctor (SignalR)
        var n = NotificationFactory.Create("booking", doctor.UserId, patient.User!.FullName, start);
        await _notifications.SendAsync(n);
        return Result.Success(appointment);
    }

    public async Task<Result> CancelAsync(int appointmentId, int patientId)
    {
        var a = await _uow.Appointments.GetWithDetailsAsync(appointmentId);
        if (a == null || a.PatientId != patientId) return Result.Fail("Appointment not found.");
        if (a.Status == AppointmentStatus.Cancelled || a.Status == AppointmentStatus.Completed || a.Status == AppointmentStatus.Rejected)
            return Result.Fail("This appointment cannot be cancelled.");

        a.Status = AppointmentStatus.Cancelled;
        await _uow.SaveAsync();

        var n = NotificationFactory.Create("cancel", a.Doctor!.UserId, a.Patient!.User!.FullName, a.Start);
        await _notifications.SendAsync(n);
        return Result.Success(a);
    }

    public async Task<Result> RescheduleAsync(int appointmentId, int patientId, DateTime newStart)
    {
        await using var transaction = await _uow.BeginTransactionAsync();

        var a = await _uow.Appointments.GetWithDetailsAsync(appointmentId);
        if (a == null || a.PatientId != patientId) return Result.Fail("Appointment not found.");
        if (a.Status != AppointmentStatus.Pending && a.Status != AppointmentStatus.Confirmed)
            return Result.Fail("This appointment cannot be changed.");

        if (!await IsSlotFreeAsync(a.DoctorId, newStart))
            return Result.Fail("The new time conflicts with another booking.");
        if (await _uow.Appointments.PatientBusyAsync(patientId, newStart, a.Id))
            return Result.Fail("You already have another appointment at this time.");

        var minutes = (int)(a.End - a.Start).TotalMinutes;
        a.Start = newStart;
        a.End = newStart.AddMinutes(minutes);
        a.Status = AppointmentStatus.Pending;
        a.ReminderSent = false;
        try
        {
            await _uow.SaveAsync();
        }
        catch (DbUpdateException)
        {
            return Result.Fail("This time was just booked by someone else. Please pick another time.");
        }
        await transaction.CommitAsync();

        var n = NotificationFactory.Create("booking", a.Doctor!.UserId, a.Patient!.User!.FullName + " (rescheduled)", newStart);
        await _notifications.SendAsync(n);
        return Result.Success(a);
    }

    public async Task<Result> SetStatusAsync(int appointmentId, int doctorId, AppointmentStatus status)
    {
        var a = await _uow.Appointments.GetWithDetailsAsync(appointmentId);
        if (a == null || a.DoctorId != doctorId) return Result.Fail("Appointment not found.");
        if (a.Status != AppointmentStatus.Pending) return Result.Fail("This request was already answered.");

        a.Status = status;
        await _uow.SaveAsync();

        var doctorName = a.Doctor!.User!.FullName;
        if (status == AppointmentStatus.Confirmed)
            await _notifications.SendAsync(NotificationFactory.Create("confirmed", a.Patient!.UserId, doctorName, a.Start));
        if (status == AppointmentStatus.Rejected)
            await _notifications.SendAsync(NotificationFactory.Create("rejected", a.Patient!.UserId, doctorName, a.Start));
        return Result.Success(a);
    }

    public async Task<Result> CompleteAsync(int appointmentId, int doctorId)
    {
        var a = await _uow.Appointments.GetWithDetailsAsync(appointmentId);
        if (a == null || a.DoctorId != doctorId) return Result.Fail("Appointment not found.");
        if (a.Status != AppointmentStatus.Confirmed) return Result.Fail("Only a confirmed appointment can be completed.");
        a.Status = AppointmentStatus.Completed;
        await _uow.SaveAsync();
        return Result.Success(a);
    }

    public async Task<Result> AdminCancelAsync(int appointmentId)
    {
        var a = await _uow.Appointments.GetWithDetailsAsync(appointmentId);
        if (a == null) return Result.Fail("Appointment not found.");
        a.Status = AppointmentStatus.Cancelled;
        await _uow.SaveAsync();

        await _notifications.SendAsync(NotificationFactory.Create("cancel", a.Patient!.UserId, "The clinic", a.Start));
        await _notifications.SendAsync(NotificationFactory.Create("cancel", a.Doctor!.UserId, "The clinic", a.Start));
        return Result.Success(a);
    }

    public Task<List<Appointment>> GetForPatientAsync(int patientId)
    {
        return _uow.Appointments.GetForPatientAsync(patientId);
    }

    public Task<List<Appointment>> GetForDoctorAsync(int doctorId)
    {
        return _uow.Appointments.GetForDoctorAsync(doctorId);
    }

    public async Task<Appointment?> GetForDoctorByIdAsync(int doctorId, int appointmentId)
    {
        var all = await _uow.Appointments.GetForDoctorAsync(doctorId);
        return all.FirstOrDefault(a => a.Id == appointmentId);
    }

    public async Task<List<Appointment>> GetPendingForDoctorAsync(int doctorId, bool onlyFuture)
    {
        var all = await _uow.Appointments.GetForDoctorAsync(doctorId);
        return all.Where(a => a.Status == AppointmentStatus.Pending && (!onlyFuture || a.Start > DateTime.Now)).ToList();
    }

    public async Task<List<Appointment>> GetTodayForDoctorAsync(int doctorId)
    {
        var all = await _uow.Appointments.GetForDoctorAsync(doctorId);
        return all.Where(a => a.Start.Date == DateTime.Today
            && a.Status != AppointmentStatus.Cancelled && a.Status != AppointmentStatus.Rejected).ToList();
    }

    public async Task<List<Appointment>> GetUpcomingForDoctorAsync(int doctorId, int count)
    {
        var all = await _uow.Appointments.GetForDoctorAsync(doctorId);
        return all.Where(a => a.Start.Date > DateTime.Today && a.Status == AppointmentStatus.Confirmed).Take(count).ToList();
    }

    // confirmed visits that already started, the doctor can write a record for them
    public async Task<List<Appointment>> GetReadyForRecordAsync(int doctorId)
    {
        var all = await _uow.Appointments.GetForDoctorAsync(doctorId);
        return all.Where(a => a.Status == AppointmentStatus.Confirmed && a.Start.Date <= DateTime.Today).ToList();
    }

    public async Task<List<CalendarEvent>> GetCalendarEventsAsync(int doctorId)
    {
        var all = await _uow.Appointments.GetForDoctorAsync(doctorId);
        var events = new List<CalendarEvent>();
        foreach (var a in all)
        {
            if (a.Status != AppointmentStatus.Pending && a.Status != AppointmentStatus.Confirmed && a.Status != AppointmentStatus.Completed) continue;

            var pending = a.Status == AppointmentStatus.Pending;
            events.Add(new CalendarEvent
            {
                Id = a.Id,
                Title = a.Patient!.User!.FullName + (pending ? " (pending)" : ""),
                Start = a.Start.ToString("yyyy-MM-ddTHH:mm:ss"),
                End = a.End.ToString("yyyy-MM-ddTHH:mm:ss"),
                Color = pending ? "#c9a24b" : "#14213d"
            });
        }
        return events;
    }

    // called by the background service every few minutes
    public async Task SendDueRemindersAsync()
    {
        var settings = await GetSettingsAsync();
        var limit = DateTime.Now.AddHours(settings.ReminderHours);

        var due = await _uow.Appointments.Query()
            .Include(a => a.Doctor).ThenInclude(d => d!.User)
            .Include(a => a.Patient)
            .Where(a => a.Status == AppointmentStatus.Confirmed && !a.ReminderSent && a.Start > DateTime.Now && a.Start <= limit)
            .ToListAsync();

        foreach (var a in due)
        {
            var n = NotificationFactory.Create("reminder", a.Patient!.UserId, a.Doctor!.User!.FullName, a.Start);
            await _notifications.SendAsync(n);
            a.ReminderSent = true;
        }
        await _uow.SaveAsync();
    }
}
