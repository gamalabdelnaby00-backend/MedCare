using MedCare.Domain.MedicalRecords;
namespace MedCare.Application.MedicalRecords.Interfaces;
public interface IMedicalRecordRepository
{
    Task<MedicalRecord?> GetByPatientIdAsync(Guid patientId,CancellationToken cancellationToken = default);
    Task<MedicalVisit?> GetVisitByIdAsync(Guid visitId,CancellationToken cancellationToken = default);
    Task<bool> HasVisitForAppointmentAsync(Guid appointmentId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<MedicalVisit>> GetVisitsByPatientAsync(Guid patientId,CancellationToken cancellationToken = default);
    Task AddMedicalRecordAsync(MedicalRecord medicalRecord,CancellationToken cancellationToken = default);
    Task AddMedicalVisitAsync(MedicalVisit medicalVisit,CancellationToken cancellationToken = default);
}
