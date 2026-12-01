using MediCare.Data.Entities;
using MediCare.Data.Repositories;
using MediCare.Services.Implementation;
using Microsoft.EntityFrameworkCore;

namespace MediCare.Services.Interface;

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
