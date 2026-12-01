using MediCare.Data.Entities;

namespace MediCare.Services.Implementation;

public static class AppointmentFactory
{
    public static Appointment Create(AppointmentType type, int doctorId, int patientId, DateTime start, int minutes, string? notes)
    {
        var appointment = new Appointment();
        appointment.DoctorId = doctorId;
        appointment.PatientId = patientId;
        appointment.Type = type;
        appointment.Start = start;
        appointment.Notes = notes ?? "";
        appointment.Status = AppointmentStatus.Pending;

        appointment.End = start.AddMinutes(minutes);
        return appointment;
    }
}
