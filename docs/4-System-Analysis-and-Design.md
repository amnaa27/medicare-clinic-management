# MediCare: Clinic Management & Appointment System
## 4. System Analysis & Design

**Program:** DEPI | **Deadline:** 6 Nov 2026 | **Updated to match the implemented code (v3)**

All diagrams are written in Mermaid, so GitHub shows them as drawings.

---

# 1. Problem Statement, Requirements and Architecture

## 1.1 Problem Statement & Objectives
The problem statement, objectives and scope are in `1-Project-Planning-and-Management.md` (section 1.1).

## 1.2 Functional & Non-Functional Requirements
The full requirements are in `3-Requirements-Gathering.md` (sections 3.4 and 3.5).

## 1.3 Use Case Diagram

```mermaid
flowchart LR
    Patient([Patient])
    Doctor([Doctor])
    Admin([Admin])
    Sms([Twilio SMS])
    Mail([SendGrid Email])

    subgraph sys ["MediCare System"]
        UC1["Register and log in"]
        UC2["Search doctors"]
        UC3["Book appointment"]
        UC4["Cancel or reschedule appointment"]
        UC5["View appointments and history"]
        UC6["View medical records and prescriptions"]
        UC7["Update profile and medical history"]
        UC8["Manage notification preferences"]
        UC9["Manage working hours and vacation days"]
        UC10["Confirm or reject appointment"]
        UC11["Create medical record"]
        UC12["Issue prescription"]
        UC13["Approve doctor registration"]
        UC14["Manage patients, doctors, specializations and settings"]
        UC15["View analytics and export reports"]
        UC16["Send appointment reminders"]
    end

    Patient --- UC1
    Patient --- UC2
    Patient --- UC3
    Patient --- UC4
    Patient --- UC5
    Patient --- UC6
    Patient --- UC7
    Patient --- UC8
    Doctor --- UC1
    Doctor --- UC9
    Doctor --- UC10
    Doctor --- UC11
    Doctor --- UC12
    Admin --- UC1
    Admin --- UC13
    Admin --- UC14
    Admin --- UC15
    UC16 --- Sms
    UC16 --- Mail
```

The detailed descriptions of the main use cases (UC-01 to UC-05) are in `3-Requirements-Gathering.md` (section 3.3).

## 1.4 Software Architecture

MediCare uses the **MVC** pattern inside an **N-Tier** architecture. The code is split into three layers (plus a test project), and each layer only talks to the layer below it.

```mermaid
flowchart TB
    User([Browser])

    subgraph Web ["Presentation Layer (MediCare.Web)"]
        Ctrl["Controllers"]
        View["Razor Views and ViewModels"]
        Hub["SignalR NotificationHub"]
        Job["ReminderBackgroundService"]
    end

    subgraph BLL ["Business Logic Layer (MediCare.Services)"]
        Svc["Services: Appointment, Doctor, Medical, Admin, Report, Notification"]
        Fac["Factories: AppointmentFactory, NotificationFactory"]
        Snd["Senders: TwilioSmsSender, SendGridEmailSender"]
    end

    subgraph DAL ["Data Access Layer (MediCare.Data)"]
        Repo["Repositories and Unit of Work"]
        Ctx["EF Core DbContext + DbSeeder"]
    end

    DB[("SQL Server / Azure SQL")]
    Ext["Twilio and SendGrid"]

    User --> Ctrl
    Ctrl --> View
    View --> User
    Ctrl --> Svc
    Job --> Svc
    Svc --> Fac
    Svc --> Hub
    Hub --> User
    Svc --> Repo
    Repo --> Ctx
    Ctx --> DB
    Svc --> Snd
    Snd --> Ext
```

**Patterns used:** Repository, Unit of Work, Factory (appointment and notification types) and Dependency Injection (registered in `Program.cs`).

**Note on authentication:** registration and login use ASP.NET Identity (`UserManager`, `SignInManager`) directly from `AccountController`, so there is no separate `AuthService`.

---

# 2. Database Design & Data Modeling

## 2.1 ER Diagram

```mermaid
erDiagram
    ApplicationUser ||--o| Doctor : "is a"
    ApplicationUser ||--o| Patient : "is a"
    ApplicationUser ||--o{ Notification : receives
    Specialization ||--o{ Doctor : has
    Doctor ||--o{ DoctorAvailability : sets
    Doctor ||--o{ Vacation : takes
    Doctor ||--o{ Appointment : receives
    Patient ||--o{ Appointment : books
    Patient ||--o{ MedicalRecord : has
    Doctor ||--o{ MedicalRecord : writes
    MedicalRecord ||--o{ MedicalDocument : attaches
    MedicalRecord ||--o{ Prescription : includes
    Prescription ||--|{ PrescriptionItem : lists

    ApplicationUser {
        string Id PK
        string Email
        string FullName
        string PhoneNumber
        bool IsSuspended
        bool NotifySms
        bool NotifyEmail
        bool NotifyInApp
    }
    Specialization {
        int Id PK
        string Name
        string Icon
    }
    Doctor {
        int Id PK
        string UserId FK
        int SpecializationId FK
        string City
        decimal ConsultationFee
        string Bio
        string ProfileImage
        string LicenseNumber
        bool IsApproved
    }
    Patient {
        int Id PK
        string UserId FK
        datetime DateOfBirth
        string Gender
        string BloodType
        string Allergies
        string MedicalHistory
    }
    DoctorAvailability {
        int Id PK
        int DoctorId FK
        int Day
        time StartTime
        time EndTime
    }
    Vacation {
        int Id PK
        int DoctorId FK
        datetime StartDate
        datetime EndDate
        string Reason
    }
    Appointment {
        int Id PK
        int DoctorId FK
        int PatientId FK
        datetime Start
        datetime End
        int Status
        int Type
        string Notes
        bool ReminderSent
        datetime CreatedAt
    }
    MedicalRecord {
        int Id PK
        int PatientId FK
        int DoctorId FK
        int AppointmentId
        string Symptoms
        string Diagnosis
        string TreatmentNotes
        datetime CreatedAt
    }
    MedicalDocument {
        int Id PK
        int MedicalRecordId FK
        string FileName
        string StoredName
        long Size
        datetime UploadedAt
    }
    Prescription {
        int Id PK
        int MedicalRecordId FK
        int DoctorId FK
        int PatientId FK
        datetime Date
        string Notes
    }
    PrescriptionItem {
        int Id PK
        int PrescriptionId FK
        string Medication
        string Dose
        string Frequency
        string Duration
    }
    Notification {
        int Id PK
        string UserId
        string Title
        string Message
        string Kind
        bool IsRead
        datetime CreatedAt
    }
    ClinicSetting {
        int Id PK
        string ClinicName
        string Address
        int AppointmentMinutes
        int ReminderHours
    }
```

`ClinicSetting` is a single-row configuration table (clinic name, address, appointment length in minutes and reminder time in hours), so it has no relationships.

`AppointmentStatus` values: `0 Pending, 1 Confirmed, 2 Rejected, 3 Cancelled, 4 Completed`.
`AppointmentType` values: `0 CheckUp, 1 FollowUp, 2 Consultation`.

## 2.2 Logical Schema

Foreign keys are written as `FK -> Table`.

- **ApplicationUser**(Id PK, Email, FullName, PhoneNumber, IsSuspended, NotifySms, NotifyEmail, NotifyInApp) plus the standard Identity columns
- **Specialization**(Id PK, Name, Icon)
- **Doctor**(Id PK, UserId FK -> ApplicationUser, SpecializationId FK -> Specialization, ConsultationFee, City, Bio, ProfileImage, LicenseNumber, IsApproved)
- **Patient**(Id PK, UserId FK -> ApplicationUser, DateOfBirth, Gender, BloodType, Allergies, MedicalHistory)
- **DoctorAvailability**(Id PK, DoctorId FK -> Doctor, Day, StartTime, EndTime)
- **Vacation**(Id PK, DoctorId FK -> Doctor, StartDate, EndDate, Reason)
- **Appointment**(Id PK, DoctorId FK -> Doctor, PatientId FK -> Patient, Start, End, Status, Type, Notes, ReminderSent, CreatedAt)
- **MedicalRecord**(Id PK, PatientId FK -> Patient, DoctorId FK -> Doctor, AppointmentId (nullable), Symptoms, Diagnosis, TreatmentNotes, CreatedAt)
- **MedicalDocument**(Id PK, MedicalRecordId FK -> MedicalRecord, FileName, StoredName, Size, UploadedAt)
- **Prescription**(Id PK, MedicalRecordId FK -> MedicalRecord, DoctorId FK -> Doctor, PatientId FK -> Patient, Date, Notes)
- **PrescriptionItem**(Id PK, PrescriptionId FK -> Prescription, Medication, Dose, Frequency, Duration)
- **Notification**(Id PK, UserId, Title, Message, Kind, IsRead, CreatedAt)
- **ClinicSetting**(Id PK, ClinicName, Address, AppointmentMinutes, ReminderHours)

## 2.3 Physical Schema (SQL Server)

The tables are created by EF Core (`EnsureCreated`, or migrations once they are added). The most important table, `Appointments`, and its indexes look like this:

```sql
CREATE TABLE Appointments (
    Id           INT IDENTITY(1,1) PRIMARY KEY,
    DoctorId     INT           NOT NULL REFERENCES Doctors(Id),
    PatientId    INT           NOT NULL REFERENCES Patients(Id),
    Start        DATETIME2     NOT NULL,
    [End]        DATETIME2     NOT NULL,
    Status       INT           NOT NULL,   -- 0 Pending, 1 Confirmed, 2 Rejected, 3 Cancelled, 4 Completed
    Type         INT           NOT NULL,   -- 0 CheckUp, 1 FollowUp, 2 Consultation
    Notes        NVARCHAR(MAX) NOT NULL,
    ReminderSent BIT           NOT NULL,
    CreatedAt    DATETIME2     NOT NULL
);

-- A doctor cannot have two active appointments at the same start time
CREATE UNIQUE INDEX IX_Appointments_DoctorId_Start
    ON Appointments (DoctorId, Start) WHERE Status IN (0, 1);

-- A patient cannot have two active appointments at the same start time
CREATE UNIQUE INDEX IX_Appointments_PatientId_Start
    ON Appointments (PatientId, Start) WHERE Status IN (0, 1);
```

Only **Pending** and **Confirmed** appointments block a slot, so a Rejected, Cancelled or Completed appointment frees it.

Other physical decisions:
- Primary keys are `INT IDENTITY`, except `AspNetUsers.Id`, which is a string (ASP.NET Identity).
- Appointment, medical record and prescription foreign keys to Doctor and Patient use `ON DELETE NO ACTION` (Restrict) to avoid multiple cascade paths and to protect history. Availability, vacations, documents and prescription items cascade.
- `Doctor.ConsultationFee` is `decimal(10,2)`.
- Text fields use `NVARCHAR`, so Arabic and English data are both supported.
- Uploaded files are stored on disk in `App_Data/uploads` (random file name), and only `StoredName` and the original `FileName` are saved in the database.

## 2.4 Normalization

The schema is in **Third Normal Form (3NF)**:
- Each column holds one value (for example, medications are rows in `PrescriptionItems`, not a text list inside `Prescriptions`).
- Doctor specializations are stored once in `Specializations` and referenced by key.
- Working hours and vacations are separate tables because a doctor has many of them.
- No column depends on another non-key column.

---

# 3. Data Flow & System Behavior

## 3.1 Data Flow Diagram: Level 0 (Context)

```mermaid
flowchart LR
    Patient([Patient])
    Doctor([Doctor])
    Admin([Admin])
    Twilio([Twilio])
    SendGrid([SendGrid])
    System(("MediCare System"))

    Patient -->|"registration, search, booking requests"| System
    System -->|"free slots, appointment status, records, prescriptions"| Patient
    Doctor -->|"schedule, appointment decisions, records, prescriptions"| System
    System -->|"appointment requests, patient history"| Doctor
    Admin -->|"approvals, clinic settings, report requests"| System
    System -->|"statistics, reports"| Admin
    System -->|"SMS requests"| Twilio
    System -->|"email requests"| SendGrid
```

## 3.2 Data Flow Diagram: Level 1

```mermaid
flowchart LR
    Patient([Patient])
    Doctor([Doctor])
    Admin([Admin])
    Ext([Twilio and SendGrid])

    P1(["1.0 Manage accounts"])
    P2(["2.0 Manage appointments"])
    P3(["3.0 Manage medical records and prescriptions"])
    P4(["4.0 Send notifications"])
    P5(["5.0 Analytics and reports"])

    D1[("D1 Users")]
    D2[("D2 Doctors and schedules")]
    D3[("D3 Appointments")]
    D4[("D4 Records and prescriptions")]
    D5[("D5 Notifications")]

    Patient -->|"registration data"| P1
    Doctor -->|"registration data"| P1
    Admin -->|"approvals"| P1
    P1 <--> D1
    P1 <--> D2

    Patient -->|"booking, cancel, reschedule"| P2
    Doctor -->|"schedule, confirm or reject"| P2
    P2 <--> D2
    P2 <--> D3
    P2 -->|"appointment events"| P4

    Doctor -->|"diagnosis, prescription"| P3
    P3 <--> D4
    P3 -->|"history"| Patient

    P4 <--> D5
    P4 -->|"SMS and email"| Ext
    P4 -->|"notifications"| Patient

    D3 --> P5
    D2 --> P5
    P5 -->|"charts, reports"| Admin
```

## 3.3 Sequence Diagrams

### SD-1: Register and log in

```mermaid
sequenceDiagram
    actor User
    participant Web as AccountController
    participant Id as Identity (UserManager, SignInManager)
    participant DB as Database
    User->>Web: Submit email and password
    Web->>Id: FindByEmail, then PasswordSignIn
    Id->>DB: Find user and check password hash
    DB-->>Id: User data
    alt Valid credentials and account not suspended
        Id-->>Web: Success
        Web-->>User: Redirect to Home (dashboard for the role)
    else Wrong password or suspended
        Id-->>Web: Failure
        Web-->>User: Show error message
    end
```

A doctor who registers is saved with `IsApproved = false`. The doctor can log in, but is not listed in the search and cannot receive bookings until the Admin approves.

### SD-2: Search doctors and book an appointment

```mermaid
sequenceDiagram
    actor Patient
    participant Web as AppointmentsController
    participant Svc as AppointmentService
    participant UoW as UnitOfWork
    participant DB as Database
    participant Notif as NotificationService
    participant Hub as SignalR Hub
    Patient->>Web: Open a doctor (Book page)
    Web->>Svc: GetFreeSlotsAsync(doctorId, from, to)
    Svc->>UoW: Read working hours, vacations, taken starts
    UoW->>DB: Query
    DB-->>UoW: Data
    Svc-->>Web: Free slots
    Web-->>Patient: Show slots in FullCalendar (FreeSlots JSON)
    Patient->>Web: Select a slot and confirm (POST Book)
    Web->>Svc: BookAsync(patientId, doctorId, start, type, notes)
    Svc->>UoW: Begin transaction, re-check slot and patient clash
    Svc->>UoW: AppointmentFactory.Create, then SaveAsync
    UoW->>DB: INSERT
    alt Slot still free
        DB-->>UoW: Saved as Pending
        Svc->>Notif: Send "booking" notification to the doctor
        Notif->>Hub: Push live message
        Svc-->>Web: Success
        Web-->>Patient: Booking confirmation
    else Booked at the same moment by someone else
        DB-->>UoW: Unique index violation
        Svc-->>Web: "Please pick another time"
        Web-->>Patient: Show message
    end
```

### SD-3: Cancel or reschedule an appointment

```mermaid
sequenceDiagram
    actor Patient
    participant Web as AppointmentsController
    participant Svc as AppointmentService
    participant DB as Database
    participant Notif as NotificationService
    Patient->>Web: Choose cancel or reschedule
    alt Cancel (POST Cancel)
        Web->>Svc: CancelAsync(appointmentId, patientId)
        Svc->>DB: Status = Cancelled
    else Reschedule (POST Reschedule)
        Patient->>Web: Pick a new free slot
        Web->>Svc: RescheduleAsync(appointmentId, patientId, newStart)
        Svc->>DB: Check conflict, update Start and End, Status = Pending, ReminderSent = false
    end
    DB-->>Svc: Saved
    Svc->>Notif: Notify the doctor
    Svc-->>Web: Result
    Web-->>Patient: Show updated appointment
```

A rescheduled appointment goes back to **Pending**, so the doctor must confirm the new time.

### SD-4: Confirm or reject an appointment

```mermaid
sequenceDiagram
    actor Doctor
    participant Web as DoctorPanelController
    participant Svc as AppointmentService
    participant DB as Database
    participant Notif as NotificationService
    actor Patient
    Doctor->>Web: Open Requests
    Doctor->>Web: Confirm or Reject (POST)
    Web->>Svc: SetStatusAsync(appointmentId, doctorId, status)
    Svc->>DB: Save Confirmed or Rejected (only if Pending)
    Note over DB: A Rejected appointment no longer blocks the slot
    Svc->>Notif: Send "confirmed" or "rejected"
    Notif-->>Patient: Live notification (SignalR), plus SMS and email if enabled
    Svc-->>Web: Done
    Web-->>Doctor: Updated list
```

### SD-5: Create a medical record and prescription

```mermaid
sequenceDiagram
    actor Doctor
    participant Web as DoctorPanelController
    participant Svc as MedicalService
    participant UoW as UnitOfWork
    participant DB as Database
    Doctor->>Web: Enter symptoms, diagnosis, treatment notes, attach files
    Web->>Svc: CreateRecordAsync(doctorId, patientId, appointmentId, ...)
    Svc->>UoW: Add record
    Svc->>UoW: If the appointment is Confirmed, set it to Completed
    UoW->>DB: Save
    Web->>Web: Save files (.jpg, .png, .pdf, max 10 MB) to App_Data/uploads
    Web->>Svc: AddDocumentAsync(recordId, fileName, storedName, size)
    opt Add prescription
        Doctor->>Web: Enter medication lines (NewPrescription)
        Web->>Svc: CreatePrescriptionAsync(recordId, notes, lines)
        Svc->>UoW: Add prescription and items
        UoW->>DB: Save
    end
    Web-->>Doctor: Records list or print-friendly prescription
```

### SD-6: Approve a doctor registration

```mermaid
sequenceDiagram
    actor Admin
    participant Web as AdminController
    participant Svc as AdminService
    participant DB as Database
    Admin->>Web: Open Doctors (pending list first)
    Admin->>Web: Approve or Reject (POST)
    Web->>Svc: SetDoctorApprovedAsync(doctorId, approved)
    Svc->>DB: Update Doctor.IsApproved
    Svc-->>Web: Done
    Web-->>Admin: Updated list
```

### SD-7: Send an appointment reminder

```mermaid
sequenceDiagram
    participant Job as ReminderBackgroundService (every 10 min)
    participant Svc as AppointmentService
    participant DB as Database
    participant Notif as NotificationService
    participant SMS as Twilio
    participant Mail as SendGrid
    Job->>Svc: SendDueRemindersAsync()
    Svc->>DB: Find Confirmed appointments starting within ReminderHours (default 24) with ReminderSent = false
    DB-->>Svc: Appointments
    loop Each appointment
        Svc->>Notif: Send "reminder" to the patient
        opt NotifyInApp
            Notif->>DB: Save notification and push with SignalR
        end
        opt NotifySms and phone number
            Notif->>SMS: Send SMS
        end
        opt NotifyEmail
            Notif->>Mail: Send email
        end
        Svc->>DB: ReminderSent = true
    end
```

SMS and email are sent only for reminders and for confirm/reject answers. When the Twilio or SendGrid keys are empty, the message is written to the log instead.

## 3.4 Activity Diagram: Book an appointment

```mermaid
flowchart TD
    Start([Start]) --> Login["Patient logs in"]
    Login --> Search["Search doctors by specialization, city, name, day"]
    Search --> Select["Select a doctor"]
    Select --> Slots["View free slots in the calendar"]
    Slots --> Pick["Pick a date and time"]
    Pick --> Check{"Slot still free?"}
    Check -- No --> Slots
    Check -- Yes --> Save["Save appointment as Pending"]
    Save --> NotifyDoc["Notify the doctor"]
    NotifyDoc --> Decision{"Doctor decision"}
    Decision -- Confirm --> Confirmed["Status: Confirmed, notify patient"]
    Decision -- Reject --> Rejected["Status: Rejected, slot is free again, notify patient"]
    Confirmed --> Reminder["Send reminder 24 hours before"]
    Reminder --> Visit["Doctor saves the medical record"]
    Visit --> Done["Status: Completed"]
    Done --> End([End])
    Rejected --> End
```

## 3.5 State Diagrams

### Appointment states

```mermaid
stateDiagram-v2
    [*] --> Pending : Patient books
    Pending --> Confirmed : Doctor confirms
    Pending --> Rejected : Doctor rejects
    Pending --> Cancelled : Patient or admin cancels
    Pending --> Pending : Patient reschedules
    Confirmed --> Cancelled : Patient or admin cancels
    Confirmed --> Pending : Patient reschedules (needs new confirmation)
    Confirmed --> Completed : Doctor saves the visit record
    Rejected --> [*]
    Cancelled --> [*]
    Completed --> [*]
```

### Doctor account states

```mermaid
stateDiagram-v2
    [*] --> PendingApproval : Doctor registers (IsApproved = false)
    PendingApproval --> Approved : Admin approves
    PendingApproval --> PendingApproval : Admin rejects (stays not approved)
    Approved --> PendingApproval : Admin revokes approval
```

A doctor with `IsApproved = false` is hidden from the doctor list and cannot be booked. Patient accounts can be **suspended** (`IsSuspended`) by the Admin, and a suspended user cannot log in.

## 3.6 Class Diagram

```mermaid
classDiagram
    class Specialization {
        +int Id
        +string Name
        +string Icon
    }
    class Doctor {
        +int Id
        +string UserId
        +int SpecializationId
        +string City
        +decimal ConsultationFee
        +bool IsApproved
    }
    class Patient {
        +int Id
        +string UserId
        +DateTime DateOfBirth
        +string BloodType
        +string Allergies
        +string MedicalHistory
    }
    class DoctorAvailability {
        +int Id
        +DayOfWeek Day
        +TimeSpan StartTime
        +TimeSpan EndTime
    }
    class Vacation {
        +int Id
        +DateTime StartDate
        +DateTime EndDate
    }
    class Appointment {
        +int Id
        +DateTime Start
        +DateTime End
        +AppointmentStatus Status
        +AppointmentType Type
        +bool ReminderSent
    }
    class MedicalRecord {
        +int Id
        +string Symptoms
        +string Diagnosis
        +string TreatmentNotes
    }
    class Prescription {
        +int Id
        +DateTime Date
        +string Notes
    }
    class PrescriptionItem {
        +string Medication
        +string Dose
        +string Frequency
        +string Duration
    }
    class IRepository~T~ {
        <<interface>>
        +GetByIdAsync(id)
        +Query()
        +AddAsync(entity)
        +Update(entity)
        +Remove(entity)
    }
    class IUnitOfWork {
        <<interface>>
        +IDoctorRepository Doctors
        +IPatientRepository Patients
        +IAppointmentRepository Appointments
        +IMedicalRecordRepository MedicalRecords
        +SaveAsync() int
        +BeginTransactionAsync()
    }
    class IAppointmentService {
        <<interface>>
        +GetFreeSlotsAsync(doctorId, from, to)
        +BookAsync(...) Result
        +CancelAsync(...) Result
        +RescheduleAsync(...) Result
        +SetStatusAsync(...) Result
        +SendDueRemindersAsync()
    }
    class AppointmentService
    class AppointmentFactory {
        <<static>>
        +Create(type, doctorId, patientId, start, minutes, notes)
    }
    class AppointmentsController

    Specialization "1" --> "*" Doctor
    Doctor "1" --> "*" DoctorAvailability
    Doctor "1" --> "*" Vacation
    Doctor "1" --> "*" Appointment
    Patient "1" --> "*" Appointment
    Patient "1" --> "*" MedicalRecord
    MedicalRecord "1" --> "*" Prescription
    Prescription "1" --> "*" PrescriptionItem
    AppointmentsController --> IAppointmentService
    AppointmentService ..|> IAppointmentService
    AppointmentService --> IUnitOfWork
    AppointmentService --> AppointmentFactory
    IUnitOfWork --> IRepository~T~
```

---

# 4. UI/UX Design & Prototyping

## 4.1 Wireframes & Mockups

Five main screens are designed: login, doctor search, appointment booking, doctor dashboard and admin dashboard. Add screenshots of the five screens (taken from the running application) to `docs/images/` and link them here before submitting:

- `docs/images/login.png`
- `docs/images/doctor-search.png`
- `docs/images/booking.png`
- `docs/images/doctor-dashboard.png`
- `docs/images/admin-dashboard.png`

## 4.2 UI/UX Guidelines

**Design principles**
- **Simple and clear:** one main action per screen (for example, "Book appointment").
- **Consistent:** the same sidebar navigation, buttons and card style on every page.
- **Safe actions:** destructive actions (cancel, reject) use a red outline, and confirmations use the main teal color.
- **Clear feedback:** every form shows an error message next to the invalid field, and success or error messages after saving.
- **Responsive:** Bootstrap 5 grid, works on desktop and mobile.

**Color scheme**

| Use | Color |
|---|---|
| Primary (buttons, links, brand) | `#0E7C7B` teal |
| Primary light (backgrounds, tags) | `#E3F3F2` |
| Text | `#12302F` |
| Secondary text | `#4A6766` |
| Page background | `#F6F9F9` |
| Borders | `#D9E5E5` |
| Pending status | `#FFF1D6` background, `#7A4B00` text |
| Danger (reject, cancel) | `#B3261E` |

A dark mode uses the same colors on a dark background.

**Typography**
- Font: **DM Sans** (400 regular, 500 medium, 700 bold), with a sans-serif fallback.
- Page title 32px, section title 20px, body 15px, small text 13 to 14px.

**Accessibility**
- Text and background colors keep a high contrast ratio.
- Buttons and inputs are easy to tap.
- Every input has a visible label.
- Status is shown with text and color together, not color alone.
- The main menu has an `aria-label`, and toast messages use `aria-live`.
- Dark/light mode toggle.

---

# 5. System Deployment & Integration

## 5.1 Technology Stack

- **Backend:** ASP.NET Core MVC (.NET 8), Entity Framework Core, ASP.NET Identity
- **Frontend:** Razor Views, Bootstrap 5, FullCalendar.js, Chart.js, jQuery
- **Database:** SQL Server (LocalDB for development, Azure SQL Database in production)
- **Real-time:** SignalR (Azure SignalR Service in production, switched on by a connection string)
- **External services:** Twilio (SMS), SendGrid (email)
- **Reports:** QuestPDF (PDF) and ClosedXML (Excel)
- **Cloud:** Microsoft Azure App Service
- **Source control and CI/CD:** GitHub and GitHub Actions (`.github/workflows/azure.yml`)

## 5.2 Component Diagram

```mermaid
flowchart TB
    subgraph Web ["MediCare.Web"]
        Ctrl["Controllers"]
        Views["Views and ViewModels"]
        Hub["NotificationHub + SignalRNotifier"]
        Job["ReminderBackgroundService"]
    end
    subgraph Services ["MediCare.Services"]
        Appt["AppointmentService"]
        Doc["DoctorService"]
        Med["MedicalService"]
        Adm["AdminService"]
        Rep["ReportService"]
        Notif["NotificationService"]
        Fac["Factories"]
        Snd["TwilioSmsSender, SendGridEmailSender"]
    end
    subgraph Data ["MediCare.Data"]
        Repos["Repositories"]
        UoW["Unit of Work"]
        Ctx["DbContext + DbSeeder"]
    end
    Ctrl --> Views
    Ctrl --> Appt
    Ctrl --> Doc
    Ctrl --> Med
    Ctrl --> Adm
    Ctrl --> Rep
    Job --> Appt
    Appt --> Fac
    Appt --> Notif
    Notif --> Hub
    Notif --> Snd
    Appt --> UoW
    Doc --> UoW
    Med --> UoW
    Adm --> UoW
    Rep --> UoW
    Notif --> UoW
    UoW --> Repos
    Repos --> Ctx
    Snd --> Twilio["Twilio API"]
    Snd --> SendGrid["SendGrid API"]
    Ctx --> SQL[("SQL Database")]
```

## 5.3 Deployment Diagram

```mermaid
flowchart LR
    Client["User device: web browser"]

    subgraph Azure ["Microsoft Azure"]
        App["Azure App Service: MediCare.Web, Services, Data"]
        SignalR["Azure SignalR Service"]
        SQL[("Azure SQL Database")]
        Files["Uploaded documents (App_Data/uploads)"]
    end

    Twilio["Twilio"]
    SendGrid["SendGrid"]
    GH["GitHub repository and GitHub Actions"]

    Client -->|"HTTPS"| App
    Client <-->|"WebSocket"| SignalR
    App <--> SignalR
    App --> SQL
    App --> Files
    App -->|"HTTPS API"| Twilio
    App -->|"HTTPS API"| SendGrid
    GH -->|"CI/CD deploy"| App
```

---

# 6. Additional Deliverables

## 6.1 API Documentation

MediCare is an MVC web application and does not expose a public API, so no external API documentation is needed. The pages call a few internal JSON endpoints (AJAX from FullCalendar.js), and the other routes are normal MVC form actions.

**JSON endpoints**

| Endpoint | Method | Role | Purpose |
|---|---|---|---|
| `/Appointments/FreeSlots?doctorId=&start=&end=` | GET | Patient | Free slots shown in the booking calendar |
| `/DoctorPanel/Events` | GET | Doctor | Appointments shown in the doctor calendar |

**Main MVC routes**

| Area | Routes |
|---|---|
| Account | `GET/POST /Account/Login`, `GET/POST /Account/Register`, `POST /Account/Logout` |
| Doctors | `GET /Doctors?specializationId=&city=&name=&day=` (search and filter) |
| Patient appointments | `GET /Appointments`, `GET/POST /Appointments/Book`, `POST /Appointments/Cancel/{id}`, `GET/POST /Appointments/Reschedule/{id}` |
| Patient data | `GET /Profile`, `POST /Profile/Update`, `POST /Profile/Preferences`, `GET /Records`, `GET /Records/Download/{id}`, `GET /Prescriptions`, `GET /Prescriptions/Details/{id}` |
| Notifications | `GET /Notifications` (and the SignalR hub at `/notificationHub`) |
| Doctor panel | `/DoctorPanel` (Index, Requests, Calendar, Patients, PatientInfo, WorkingHours, AddVacation, RemoveVacation, Records, NewRecord, Prescriptions, NewPrescription), `POST /DoctorPanel/Confirm/{id}`, `POST /DoctorPanel/Reject/{id}` |
| Admin | `/Admin` (Index, Doctors, Approve, Reject, EditDoctor, Patients, SetSuspended, Appointments, CancelAppointment, Specializations, SaveSpecialization, DeleteSpecialization, Settings, Reports, ExportPdf, ExportExcel) |

Every POST is protected with an anti-forgery token, and controllers use `[Authorize(Roles = ...)]`.

## 6.2 Testing & Validation

**Unit tests** (xUnit, `MediCare.Tests/BookingTests.cs`, 13 tests): slot generation from working hours, vacations, double-booking and conflict detection, cancel and reschedule rules, status rules (only a Confirmed appointment can be Completed), and the unique index.

**Planned tests (to be added):** integration test of the booking flow from controller to database, and a concurrency test where two requests book the same slot at the same time (expected result: exactly one succeeds).

**Security checks:** a patient cannot open another patient's record or prescription by changing the URL (ownership is checked in `RecordsController` and `PrescriptionsController`), and role restrictions are enforced on the server.

**User acceptance testing (UAT):**
1. A patient registers, searches for a doctor and books an appointment.
2. The doctor receives a real-time notification and confirms it.
3. The patient receives the confirmation and a reminder.
4. The doctor creates a record and a prescription, and the patient views it.
5. The admin approves a doctor and exports a report.

Each scenario is run with real users from outside the team, and the results (pass or fail, and comments) go into the UAT report.

## 6.3 Deployment Strategy

- **Hosting:** Azure App Service for the web application, Azure SQL Database for data, and Azure SignalR Service for real-time features.
- **Pipeline (GitHub Actions):** on every push to `main`, restore, build, run the tests, publish, then deploy to Azure App Service using the publish profile secret.
- **Environments:** local development (LocalDB), then the Azure production app. A staging slot can be added if time allows.
- **Database changes:** the app creates the schema on first run; for production use EF Core migrations (see README).
- **Secrets:** Twilio, SendGrid, SignalR and database keys are stored in Azure app settings or user-secrets, never in the repository. Demo accounts are created only in Development or when `Seed:DemoData` is true.
- **Scaling:** scale the App Service up (bigger plan) or out (more instances) when load grows, with Azure SignalR Service handling the connections.
- **Backup and monitoring:** automatic Azure SQL backups and Azure monitoring for uptime and response time (KPIs 1 and 2).
