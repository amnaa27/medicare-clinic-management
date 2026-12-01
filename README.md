<div align="center">

# 🏥 MediCare

### Clinic Management System

Book appointments, manage doctors and patients, keep medical records, and follow everything live.

![.NET 8](https://img.shields.io/badge/.NET-8.0-512BD4?logo=dotnet&logoColor=white)
![ASP.NET Core MVC](https://img.shields.io/badge/ASP.NET%20Core-MVC-5C2D91)
![EF Core](https://img.shields.io/badge/EF%20Core-8-0A66C2)
![SQL Server](https://img.shields.io/badge/SQL%20Server-LocalDB-CC2927?logo=microsoftsqlserver&logoColor=white)
![SignalR](https://img.shields.io/badge/SignalR-live-0F9D58)
![Tests](https://img.shields.io/badge/tests-18%20passing-2EA44F)

</div>

---

## ✨ Overview

MediCare is a web application that helps a clinic run its daily work. Patients find a doctor and book a visit from an interactive calendar. Doctors manage their schedule, requests, records and prescriptions. The admin controls the whole system and sees reports.

Everything is built with a clean three-layer structure, so every part of the code has one clear job.

## 📸 Screenshots

### Patient

| Login | Dashboard |
|:---:|:---:|
| ![Login](docs/images/01-login.png) | ![Patient dashboard](docs/images/09-p-dashboard.png) |

| Find a doctor | Book an appointment |
|:---:|:---:|
| ![Doctors](docs/images/03-doctors.png) | ![Booking](docs/images/04-booking.png) |

| My appointments | Medical history |
|:---:|:---:|
| ![Appointments](docs/images/05-appointments.png) | ![Medical history](docs/images/06-medical-history.png) |

### Doctor

| Today's schedule | Calendar |
|:---:|:---:|
| ![Doctor dashboard](docs/images/08-d-dashboard.png) | ![Calendar](docs/images/13-d-calendar.png) |

### Admin

| Manage doctors | Reports and analytics |
|:---:|:---:|
| ![Manage doctors](docs/images/16-a-doctors.png) | ![Admin dashboard](docs/images/11-a-dashboard.png) |

## 🚀 Features

### 👤 Patients
- Register and verify the account with a 6-digit code (email or SMS)
- Search doctors by specialization, location and day
- Book with an interactive calendar, with a conflict check
- Cancel or reschedule appointments
- Medical history and prescriptions (print or save as PDF)
- Profile and live notifications

### 🩺 Doctors
- Personal dashboard and calendar
- Confirm or reject appointment requests
- Working hours and vacations
- Write medical records and upload files
- Write prescriptions

### 🛡️ Admin
- Approve doctors and suspend patients
- Manage appointments, specializations and clinic settings
- Reports with charts, exported to **PDF** and **Excel**
- Audit log of every appointment change

### ⚡ For everyone
- Live notifications with **SignalR**
- Appointment reminders from a background service
- Dark mode
- Separate login tab for each role

## 🧱 Architecture

The solution has four projects:

```
MediCare
├── MediCare.Web        Controllers, views, SignalR hub, reminder service
├── MediCare.Services   Business logic: booking, conflict check, notifications, reports
├── MediCare.Data       Entities, DbContext, repositories, Unit of Work, migrations, seeder
└── MediCare.Tests      xUnit tests
```

**Design patterns used**

| Pattern | Where |
|---|---|
| Repository | Generic `Repository<T>` plus Doctor, Patient, Appointment and MedicalRecord repositories |
| Unit of Work | One place to reach all repositories and save changes |
| Factory | `AppointmentFactory` and `NotificationFactory` |
| Dependency Injection | Services and repositories are registered in `Program.cs` |

## 🛠️ Tech stack

| Area | Technology |
|---|---|
| Framework | ASP.NET Core MVC, .NET 8 |
| Database | SQL Server (LocalDB), Entity Framework Core 8 with migrations |
| Authentication | ASP.NET Core Identity with roles |
| Live updates | SignalR |
| Reports | QuestPDF (PDF), ClosedXML (Excel), Chart.js |
| Messages | Twilio (SMS), SendGrid or Gmail SMTP (email) |
| Front end | Bootstrap 5, FullCalendar |
| Tests | xUnit, SQLite, EF Core InMemory |

## ▶️ Getting started

**You need:** the .NET 8 SDK and SQL Server LocalDB (it comes with Visual Studio).

```bash
git clone https://github.com/amnaa27/medicare-clinic-management.git
cd medicare-clinic-management/MediCare.Web
dotnet run
```

Then open `http://localhost:5255`.

You can also open `MediCare.sln` in Visual Studio and press **F5**.

The database `MediCareDbV3` is created automatically on the first run, with demo data. The connection string is in `MediCare.Web/appsettings.json`.

## 🔑 Demo accounts

| Role | Email | Password |
|---|---|---|
| Admin | admin@medicare.test | Admin@123 |
| Doctor | dr.sara@medicare.test | Doctor@123 |
| Doctor | dr.omar@medicare.test | Doctor@123 |
| Patient | patient@medicare.test | Patient@123 |
| Patient | hana@medicare.test | Patient@123 |

Demo accounts are created only in Development, or when `Seed:DemoData` is `true`. Use the correct tab on the login page for each role.

## ✉️ Email and SMS settings

Never put real keys in a file that goes to GitHub. Use user-secrets on your computer (run inside `MediCare.Web`):

```bash
dotnet user-secrets init
dotnet user-secrets set "Smtp:Host" "smtp.gmail.com"
dotnet user-secrets set "Smtp:Port" "587"
dotnet user-secrets set "Smtp:User" "your.name@gmail.com"
dotnet user-secrets set "Smtp:Password" "your Gmail App Password"
dotnet user-secrets set "Smtp:FromEmail" "your.name@gmail.com"
```

- **Gmail (SMTP):** used when `Smtp:Host` is set.
- **SendGrid:** used when `Smtp:Host` is empty. Settings: `SendGrid:ApiKey`, `SendGrid:FromEmail`.
- **Twilio SMS:** `Twilio:AccountSid`, `Twilio:AuthToken`, `Twilio:FromNumber`.
- When nothing is configured, nothing is sent. The message (with the verification code) is written to the log instead.
- In Development, the fixed code `123456` works for SMS verification, so a demo needs no real SMS.

## 🧪 Tests

```bash
dotnet test
```

18 tests cover the booking rules, the unique index in the database, two patients booking the same slot at the same moment, and the audit log.

## 🔒 Security

- Anti-forgery (CSRF) protection on every POST request
- Password policy: at least 8 characters with a capital letter, a small letter and a number
- Accounts must be verified before the first login, and a doctor needs admin approval
- Double booking is blocked in the database with unique indexes
- Sessions end after 30 minutes without activity
- HTTPS redirection and HSTS

## 📚 Documentation

The `docs` folder has the full project documents:

- Project planning and management
- Literature review
- Requirements gathering
- System analysis and design
- Architecture
- Setup guide and user manual
- Azure deployment guide

## 🗃️ Database migrations

Migrations are in `MediCare.Data/Migrations` and are applied automatically when the app starts. After changing an entity:

```bash
dotnet tool install --global dotnet-ef
dotnet ef migrations add <Name> --project MediCare.Data --startup-project MediCare.Web
```

---

<div align="center">

Built with ASP.NET Core 🩺

</div>
