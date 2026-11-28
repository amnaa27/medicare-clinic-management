# Architecture

N-Tier solution with three layers and a test project.

```
MediCare.Web  ->  MediCare.Services  ->  MediCare.Data  ->  SQL Server
```

## MediCare.Data
- Entities: ApplicationUser (Identity), Specialization, Doctor, Patient, DoctorAvailability, Vacation,
  Appointment, MedicalRecord, MedicalDocument, Prescription, PrescriptionItem, Notification, ClinicSetting.
- ApplicationDbContext (EF Core, SQL Server).
- Repository pattern: generic `Repository<T>` plus Doctor, Patient and Appointment repositories.
- Unit of Work: one place to reach all repositories and call `SaveAsync()`, also starts transactions.
- DbSeeder: creates the database and demo data on first run.

## MediCare.Services
- Business rules: AppointmentService (free slots, double-booking check, cancel, reschedule, reminders),
  DoctorService, MedicalService, AdminService, NotificationService, ReportService (PDF and Excel).
- Factory pattern: AppointmentFactory (consultation, check-up, follow-up) and NotificationFactory.
- Senders: Twilio (SMS) and SendGrid (email), they only log when no keys are set.

## MediCare.Web
- Controllers and Razor views, Identity roles (Admin, Doctor, Patient).
- SignalR hub for live notifications (Azure SignalR Service can be switched on with a connection string).
- ReminderBackgroundService sends appointment reminders.
- Dependency injection is set up in Program.cs.

## Booking and conflicts
The calendar only shows free slots. When the patient confirms, `BookAsync` checks the slot again
inside a transaction (working hours, vacations, other appointments, the patient's own appointments).
If someone booked it first the patient gets a clear message.
