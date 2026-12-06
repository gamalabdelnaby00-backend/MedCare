using MedCare.Application.Common.Interfaces;
using MedCare.Application.MedicalRecords.DTOs;
using MedCare.Application.MedicalRecords.Interfaces;
using MedCare.Domain.MedicalRecords;

namespace MedCare.Application.MedicalRecords.Services;

public sealed class PrescriptionService(
    IPrescriptionRepository prescriptionRepository,
    IMedicalRecordRepository medicalRecordRepository,
    IUnitOfWork unitOfWork,
    ICurrentUserService? currentUser = null) : IPrescriptionService
{
    public async Task<PrescriptionDetailsDto> CreateAsync(CreatePrescriptionDto dto, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(dto);
        if (dto.MedicalVisitId == Guid.Empty)
            throw new ArgumentException("Medical visit ID is required.");
        if (dto.Items is null || dto.Items.Count == 0)
            throw new ArgumentException("A prescription must contain at least one medication.");
        if (dto.Items.Count > 100)
            throw new ArgumentException("A prescription cannot contain more than 100 medications.");

        var visit = await medicalRecordRepository.GetVisitByIdAsync(dto.MedicalVisitId, cancellationToken);
        if (visit is null)
            throw new KeyNotFoundException("Medical visit was not found.");
        if (currentUser?.DoctorId is Guid currentDoctorId && visit.DoctorId != currentDoctorId)
            throw new InvalidOperationException("You can only prescribe for your own visits.");

        var items = dto.Items.Select(item =>
        {
            ArgumentNullException.ThrowIfNull(item);
            var name = item.MedicationName?.Trim();
            if (string.IsNullOrWhiteSpace(name))
                throw new ArgumentException("Medication name is required.");
            if (name.Length > 300)
                throw new ArgumentException("Medication name cannot exceed 300 characters.");
            return new PrescriptionItem
            {
                MedicationName = name,
                ActiveIngredient = Clean(item.ActiveIngredient, 300),
                Dosage = Clean(item.Dosage, 200),
                Frequency = Clean(item.Frequency, 200),
                Duration = Clean(item.Duration, 100),
                Instructions = Clean(item.Instructions, 1000)
            };
        }).ToList();

        var prescription = new Prescription
        {
            MedicalVisitId = dto.MedicalVisitId,
            PrescriptionDate = DateTime.UtcNow,
            Notes = Clean(dto.Notes, 2000),
            Items = items
        };

        await prescriptionRepository.AddAsync(prescription, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Map(prescription);
    }

    public async Task<PrescriptionDetailsDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        if (id == Guid.Empty) throw new ArgumentException("Prescription ID is required.");
        var entity = await prescriptionRepository.GetByIdAsync(id, cancellationToken);
        return entity is null ? null : Map(entity);
    }

    public async Task<IReadOnlyList<PrescriptionDetailsDto>> GetByMedicalVisitAsync(Guid medicalVisitId, CancellationToken cancellationToken = default)
    {
        if (medicalVisitId == Guid.Empty) throw new ArgumentException("Medical visit ID is required.");
        if (await medicalRecordRepository.GetVisitByIdAsync(medicalVisitId, cancellationToken) is null)
            throw new KeyNotFoundException("Medical visit was not found.");
        var prescriptions = await prescriptionRepository.GetByMedicalVisitAsync(medicalVisitId, cancellationToken);
        return prescriptions.Select(Map).ToList();
    }

    private static PrescriptionDetailsDto Map(Prescription entity) => new()
    {
        Id = entity.Id,
        MedicalVisitId = entity.MedicalVisitId,
        PrescriptionDate = entity.PrescriptionDate,
        Notes = entity.Notes,
        Items = entity.Items.Select(item => new PrescriptionItemDetailsDto
        {
            Id = item.Id,
            MedicationName = item.MedicationName,
            ActiveIngredient = item.ActiveIngredient,
            Dosage = item.Dosage,
            Frequency = item.Frequency,
            Duration = item.Duration,
            Instructions = item.Instructions
        }).ToList()
    };

    private static string? Clean(string? value, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        var cleaned = value.Trim();
        if (cleaned.Length > maxLength) throw new ArgumentException($"Text cannot exceed {maxLength} characters.");
        return cleaned;
    }
}
