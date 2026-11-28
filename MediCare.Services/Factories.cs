using MediCare.Data.Entities;

namespace MediCare.Services;

// Factory pattern - creates the different types of appointments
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

// Factory pattern - creates the different types of notifications
public static class NotificationFactory
{
    public static Notification Create(string kind, string userId, string who, DateTime when)
    {
        var n = new Notification();
        n.UserId = userId;
        n.Kind = kind;
        var time = when.ToString("ddd d MMM, HH:mm");

        switch (kind)
        {
            case "booking":
                n.Title = "New booking";
                n.Message = who + " booked " + time + ".";
                break;
            case "confirmed":
                n.Title = "Appointment confirmed";
                n.Message = who + " confirmed " + time + ".";
                break;
            case "rejected":
                n.Title = "Appointment rejected";
                n.Message = who + " is unavailable on " + time + ". Please pick another time.";
                break;
            case "cancel":
                n.Title = "Appointment cancelled";
                n.Message = who + " cancelled the appointment on " + time + ".";
                break;
            case "reminder":
                n.Title = "Reminder";
                n.Message = "You have a visit on " + time + " with " + who + ".";
                break;
            case "prescription":
                n.Title = "New prescription";
                n.Message = who + " added a new prescription for you.";
                break;
            default:
                n.Title = "MediCare";
                n.Message = who;
                break;
        }
        return n;
    }
}
