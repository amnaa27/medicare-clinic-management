using MediCare.Data.Entities;
using MediCare.Data.Repositories;
using MediCare.Services.Implementation;
using Microsoft.EntityFrameworkCore;

namespace MediCare.Services.Interface;

public interface IMedicalService
{
    Task<MedicalRecord> CreateRecordAsync(int doctorId, int patientId, int? appointmentId, string symptoms, string diagnosis, string treatment);
    Task<List<MedicalRecord>> GetRecordsForPatientAsync(int patientId);
    Task<MedicalRecord?> GetRecordAsync(int id);
    Task<List<MedicalRecord>> GetRecordsByDoctorAsync(int doctorId);
    Task<MedicalDocument> AddDocumentAsync(int recordId, string fileName, string storedName, long size);
    Task<MedicalDocument?> GetDocumentAsync(int id);
    Task<List<MedicalDocument>> GetDocumentsForPatientAsync(int patientId);

    Task<Prescription> CreatePrescriptionAsync(int recordId, string? notes, List<PrescriptionLine> lines);
    Task<List<Prescription>> GetPrescriptionsForPatientAsync(int patientId);
    Task<List<Prescription>> GetPrescriptionsByDoctorAsync(int doctorId);
    Task<Prescription?> GetPrescriptionAsync(int id);

    Task CreatePatientProfileAsync(string userId);
    Task<Patient?> GetPatientByUserIdAsync(string userId);
    Task<Patient?> GetPatientAsync(int patientId);
    Task<List<Patient>> GetPatientsOfDoctorAsync(int doctorId);
    Task UpdateProfileAsync(string userId, string fullName, string? phone, DateTime? birth, string? gender, string? bloodType, string? allergies, string? history);
    Task UpdatePreferencesAsync(string userId, bool sms, bool email, bool inApp);
}
