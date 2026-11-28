using MediCare.Data.Entities;
using MediCare.Data.Repositories;
using Microsoft.EntityFrameworkCore;

namespace MediCare.Services;

public class PrescriptionLine
{
    public string Medication { get; set; } = "";
    public string Dose { get; set; } = "";
    public string Frequency { get; set; } = "";
    public string Duration { get; set; } = "";
}

public interface IMedicalService
{
    // records
    Task<MedicalRecord> CreateRecordAsync(int doctorId, int patientId, int? appointmentId, string symptoms, string diagnosis, string treatment);
    Task<List<MedicalRecord>> GetRecordsForPatientAsync(int patientId);
    Task<MedicalRecord?> GetRecordAsync(int id);
    Task<List<MedicalRecord>> GetRecordsByDoctorAsync(int doctorId);
    Task<MedicalDocument> AddDocumentAsync(int recordId, string fileName, string storedName, long size);
    Task<MedicalDocument?> GetDocumentAsync(int id);
    Task<List<MedicalDocument>> GetDocumentsForPatientAsync(int patientId);

    // prescriptions
    Task<Prescription> CreatePrescriptionAsync(int recordId, string? notes, List<PrescriptionLine> lines);
    Task<List<Prescription>> GetPrescriptionsForPatientAsync(int patientId);
    Task<List<Prescription>> GetPrescriptionsByDoctorAsync(int doctorId);
    Task<Prescription?> GetPrescriptionAsync(int id);

    // patients
    Task CreatePatientProfileAsync(string userId);
    Task<Patient?> GetPatientByUserIdAsync(string userId);
    Task<Patient?> GetPatientAsync(int patientId);
    Task<List<Patient>> GetPatientsOfDoctorAsync(int doctorId);
    Task UpdateProfileAsync(string userId, string fullName, string? phone, DateTime? birth, string? gender, string? bloodType, string? allergies, string? history);
    Task UpdatePreferencesAsync(string userId, bool sms, bool email, bool inApp);
}

public class MedicalService : IMedicalService
{
    private readonly IUnitOfWork _uow;
    private readonly INotificationService _notifications;

    public MedicalService(IUnitOfWork uow, INotificationService notifications)
    {
        _uow = uow;
        _notifications = notifications;
    }

    public async Task<MedicalRecord> CreateRecordAsync(int doctorId, int patientId, int? appointmentId, string symptoms, string diagnosis, string treatment)
    {
        var record = new MedicalRecord();
        record.DoctorId = doctorId;
        record.PatientId = patientId;
        record.AppointmentId = appointmentId;
        record.Symptoms = symptoms;
        record.Diagnosis = diagnosis;
        record.TreatmentNotes = treatment;
        await _uow.MedicalRecords.AddAsync(record);

        // the visit is done once the record is written
        if (appointmentId != null)
        {
            var appointment = await _uow.Appointments.GetByIdAsync(appointmentId.Value);
            if (appointment != null && appointment.Status == AppointmentStatus.Confirmed) appointment.Status = AppointmentStatus.Completed;
        }
        await _uow.SaveAsync();
        return record;
    }

    public Task<List<MedicalRecord>> GetRecordsForPatientAsync(int patientId)
    {
        return _uow.MedicalRecords.GetForPatientAsync(patientId);
    }

    public Task<List<MedicalRecord>> GetRecordsByDoctorAsync(int doctorId)
    {
        return _uow.MedicalRecords.GetForDoctorAsync(doctorId);
    }

    public Task<MedicalRecord?> GetRecordAsync(int id)
    {
        return _uow.MedicalRecords.GetWithDetailsAsync(id);
    }

    public async Task<MedicalDocument> AddDocumentAsync(int recordId, string fileName, string storedName, long size)
    {
        var doc = new MedicalDocument { MedicalRecordId = recordId, FileName = fileName, StoredName = storedName, Size = size };
        await _uow.MedicalDocuments.AddAsync(doc);
        await _uow.SaveAsync();
        return doc;
    }

    public Task<MedicalDocument?> GetDocumentAsync(int id)
    {
        return _uow.MedicalDocuments.Query().Include(d => d.MedicalRecord).FirstOrDefaultAsync(d => d.Id == id);
    }

    public Task<List<MedicalDocument>> GetDocumentsForPatientAsync(int patientId)
    {
        return _uow.MedicalDocuments.Query().Include(d => d.MedicalRecord)
            .Where(d => d.MedicalRecord!.PatientId == patientId).OrderByDescending(d => d.UploadedAt).ToListAsync();
    }

    public async Task<Prescription> CreatePrescriptionAsync(int recordId, string? notes, List<PrescriptionLine> lines)
    {
        var record = await _uow.MedicalRecords.Query().Include(r => r.Doctor).ThenInclude(d => d!.User)
            .Include(r => r.Patient).FirstAsync(r => r.Id == recordId);

        var prescription = new Prescription();
        prescription.MedicalRecordId = recordId;
        prescription.DoctorId = record.DoctorId;
        prescription.PatientId = record.PatientId;
        prescription.Notes = notes ?? "";

        foreach (var line in lines)
        {
            if (string.IsNullOrWhiteSpace(line.Medication)) continue;
            prescription.Items.Add(new PrescriptionItem
            {
                Medication = line.Medication, Dose = line.Dose ?? "", Frequency = line.Frequency ?? "", Duration = line.Duration ?? ""
            });
        }

        await _uow.Prescriptions.AddAsync(prescription);
        await _uow.SaveAsync();

        await _notifications.SendAsync(NotificationFactory.Create("prescription", record.Patient!.UserId, record.Doctor!.User!.FullName, DateTime.Now));
        return prescription;
    }

    public Task<List<Prescription>> GetPrescriptionsForPatientAsync(int patientId)
    {
        return _uow.Prescriptions.Query().Include(p => p.Items).Include(p => p.Doctor).ThenInclude(d => d!.User)
            .Include(p => p.Doctor).ThenInclude(d => d!.Specialization)
            .Where(p => p.PatientId == patientId).OrderByDescending(p => p.Date).ToListAsync();
    }

    public Task<List<Prescription>> GetPrescriptionsByDoctorAsync(int doctorId)
    {
        return _uow.Prescriptions.Query().Include(p => p.Items).Include(p => p.Patient).ThenInclude(x => x!.User)
            .Where(p => p.DoctorId == doctorId).OrderByDescending(p => p.Date).ToListAsync();
    }

    public Task<Prescription?> GetPrescriptionAsync(int id)
    {
        return _uow.Prescriptions.Query().Include(p => p.Items)
            .Include(p => p.Doctor).ThenInclude(d => d!.User)
            .Include(p => p.Doctor).ThenInclude(d => d!.Specialization)
            .Include(p => p.Patient).ThenInclude(x => x!.User)
            .FirstOrDefaultAsync(p => p.Id == id);
    }

    public async Task CreatePatientProfileAsync(string userId)
    {
        await _uow.Patients.AddAsync(new Patient { UserId = userId });
        await _uow.SaveAsync();
    }

    public Task<Patient?> GetPatientByUserIdAsync(string userId)
    {
        return _uow.Patients.GetByUserIdAsync(userId);
    }

    public Task<Patient?> GetPatientAsync(int patientId)
    {
        return _uow.Patients.Query().Include(p => p.User).FirstOrDefaultAsync(p => p.Id == patientId);
    }

    public async Task<List<Patient>> GetPatientsOfDoctorAsync(int doctorId)
    {
        var ids = await _uow.Appointments.Query().Where(a => a.DoctorId == doctorId).Select(a => a.PatientId).Distinct().ToListAsync();
        return await _uow.Patients.Query().Include(p => p.User).Where(p => ids.Contains(p.Id)).ToListAsync();
    }

    public async Task UpdateProfileAsync(string userId, string fullName, string? phone, DateTime? birth, string? gender, string? bloodType, string? allergies, string? history)
    {
        var patient = await _uow.Patients.GetByUserIdAsync(userId);
        if (patient == null) return;

        patient.User!.FullName = fullName;
        patient.User.PhoneNumber = phone;
        patient.DateOfBirth = birth;
        patient.Gender = gender ?? "";
        patient.BloodType = bloodType ?? "";
        patient.Allergies = allergies ?? "";
        patient.MedicalHistory = history ?? "";
        await _uow.SaveAsync();
    }

    public async Task UpdatePreferencesAsync(string userId, bool sms, bool email, bool inApp)
    {
        var user = await _uow.Users.Query().FirstAsync(u => u.Id == userId);
        user.NotifySms = sms;
        user.NotifyEmail = email;
        user.NotifyInApp = inApp;
        await _uow.SaveAsync();
    }
}
