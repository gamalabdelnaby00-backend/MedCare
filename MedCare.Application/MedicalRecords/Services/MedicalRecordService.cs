using MedCare.Application.Appointments.Interfaces;
using MedCare.Application.Common.Interfaces;
using MedCare.Application.MedicalRecords.DTOs;
using MedCare.Application.MedicalRecords.Interfaces;
using MedCare.Application.Patients.Interfaces;
using MedCare.Domain.Appointments;
using MedCare.Domain.MedicalRecords;

namespace MedCare.Application.MedicalRecords.Services;

public sealed class MedicalRecordService(
    IMedicalRecordRepository medicalRecordRepository,
    IPatientRepository patientRepository,
    IAppointmentRepository appointmentRepository,
    IUnitOfWork unitOfWork,
    ICurrentUserService? currentUser = null) : IMedicalRecordService
{
    public async Task<MedicalRecordDetailsDto?> GetByPatientIdAsync(Guid patientId, CancellationToken cancellationToken = default)
    {
        var record = await medicalRecordRepository.GetByPatientIdAsync(patientId, cancellationToken);
        return record is null ? null : MapRecord(record);
    }

    public async Task<MedicalRecordDetailsDto> UpdateForPatientAsync(Guid patientId, UpdateMedicalRecordDto dto, CancellationToken cancellationToken = default)
    {
        if (patientId == Guid.Empty)
            throw new ArgumentException("Patient id is required.", nameof(patientId));
        if (dto is null)
            throw new ArgumentNullException(nameof(dto));

        var patient = await patientRepository.GetByIdAsync(patientId, cancellationToken)
            ?? throw new KeyNotFoundException("Patient was not found.");
        if (!patient.IsActive)
            throw new InvalidOperationException("Patient is inactive.");

        var record = await medicalRecordRepository.GetByPatientIdAsync(patientId, cancellationToken);
        if (record is null)
        {
            record = new MedicalRecord { PatientId = patientId, Patient = patient };
            await medicalRecordRepository.AddMedicalRecordAsync(record, cancellationToken);
        }

        record.BloodType = TrimOrNull(dto.BloodType);
        record.Allergies = TrimOrNull(dto.Allergies);
        record.ChronicDiseases = TrimOrNull(dto.ChronicDiseases);
        record.MedicalHistory = TrimOrNull(dto.MedicalHistory);
        record.FamilyMedicalHistory = TrimOrNull(dto.FamilyMedicalHistory);
        record.UpdatedAt = DateTime.UtcNow;

        await unitOfWork.SaveChangesAsync(cancellationToken);
        return MapRecord(record);
    }

    public async Task<MedicalVisitListDto> CreateVisitAsync(Guid patientId, CreateMedicalVisitDto dto, CancellationToken cancellationToken = default)
    {
        if (patientId == Guid.Empty)
            throw new ArgumentException("Patient id is required.", nameof(patientId));
        if (dto is null)
            throw new ArgumentNullException(nameof(dto));
        if (dto.AppointmentId == Guid.Empty)
            throw new ArgumentException("Appointment id is required.", nameof(dto));

        var patient = await patientRepository.GetByIdAsync(patientId, cancellationToken)
            ?? throw new KeyNotFoundException("Patient was not found.");
        if (!patient.IsActive)
            throw new InvalidOperationException("Patient is inactive.");

        var appointment = await appointmentRepository.GetByIdAsync(dto.AppointmentId, cancellationToken)
            ?? throw new KeyNotFoundException("Appointment was not found.");
        if (appointment.PatientId != patientId)
            throw new InvalidOperationException("Appointment does not belong to this patient.");
        // A doctor account may only record visits for its own appointments.
        if (currentUser?.DoctorId is Guid currentDoctorId && appointment.DoctorId != currentDoctorId)
            throw new InvalidOperationException("You can only record visits for your own appointments.");
        if (!appointment.IsActive || appointment.Status is not (AppointmentStatus.CheckedIn or AppointmentStatus.InProgress))
            throw new InvalidOperationException("A medical visit can only be created for an active checked-in or in-progress appointment.");
        if (appointment.DoctorId == Guid.Empty)
            throw new InvalidOperationException("Appointment doctor is invalid.");
        if (await medicalRecordRepository.HasVisitForAppointmentAsync(appointment.Id, cancellationToken))
            throw new InvalidOperationException("A medical visit already exists for this appointment.");
        if (dto.Diagnoses is null || dto.Diagnoses.Any(x => x is null || string.IsNullOrWhiteSpace(x.Name)))
            throw new ArgumentException("Diagnosis name is required.", nameof(dto));
        ValidateVitalSigns(dto.VitalSigns);

        var record = await medicalRecordRepository.GetByPatientIdAsync(patientId, cancellationToken);
        if (record is null)
        {
            record = new MedicalRecord { PatientId = patientId, Patient = patient };
            await medicalRecordRepository.AddMedicalRecordAsync(record, cancellationToken);
        }

        var visit = new MedicalVisit
        {
            MedicalRecordId = record.Id,
            MedicalRecord = record,
            AppointmentId = appointment.Id,
            Appointment = appointment,
            DoctorId = appointment.DoctorId,
            Doctor = appointment.Doctor,
            VisitDate = DateTime.UtcNow,
            ChiefComplaint = TrimOrNull(dto.ChiefComplaint),
            Symptoms = TrimOrNull(dto.Symptoms),
            ExaminationNotes = TrimOrNull(dto.ExaminationNotes),
            TreatmentPlan = TrimOrNull(dto.TreatmentPlan),
            FollowUpNotes = TrimOrNull(dto.FollowUpNotes),
            Diagnoses = dto.Diagnoses.Select(x => new Diagnosis
            {
                Name = x.Name.Trim(),
                Code = TrimOrNull(x.Code),
                Description = TrimOrNull(x.Description),
                IsPrimary = x.IsPrimary
            }).ToList()
        };

        if (dto.VitalSigns is not null)
        {
            visit.VitalSigns.Add(new VitalSigns
            {
                Temperature = dto.VitalSigns.Temperature,
                BloodPressureSystolic = dto.VitalSigns.BloodPressureSystolic,
                BloodPressureDiastolic = dto.VitalSigns.BloodPressureDiastolic,
                HeartRate = dto.VitalSigns.HeartRate,
                RespiratoryRate = dto.VitalSigns.RespiratoryRate,
                OxygenSaturation = dto.VitalSigns.OxygenSaturation,
                Weight = dto.VitalSigns.Weight,
                Height = dto.VitalSigns.Height
            });
        }

        await medicalRecordRepository.AddMedicalVisitAsync(visit, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return MapVisit(visit);
    }

    public async Task<MedicalVisitListDto?> GetVisitByIdAsync(Guid visitId, CancellationToken cancellationToken = default)
    {
        var visit = await medicalRecordRepository.GetVisitByIdAsync(visitId, cancellationToken);
        return visit is null ? null : MapVisit(visit);
    }

    private static void ValidateVitalSigns(CreateVitalSignsDto? vital)
    {
        if (vital is null) return;
        if (vital.Temperature is < 25 or > 45)
            throw new ArgumentException("Temperature must be between 25 and 45 °C.");
        if (vital.BloodPressureSystolic is < 40 or > 300 || vital.BloodPressureDiastolic is < 20 or > 200)
            throw new ArgumentException("Blood pressure values are outside the allowed range.");
        if (vital.HeartRate is < 20 or > 250 || vital.RespiratoryRate is < 4 or > 80)
            throw new ArgumentException("Heart rate or respiratory rate is outside the allowed range.");
        if (vital.OxygenSaturation is < 0 or > 100)
            throw new ArgumentException("Oxygen saturation must be between 0 and 100.");
        if (vital.Weight is <= 0 or > 500 || vital.Height is <= 0 or > 300)
            throw new ArgumentException("Weight or height is outside the allowed range.");
    }

    private static string? TrimOrNull(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static MedicalRecordDetailsDto MapRecord(MedicalRecord record) => new()
    {
        Id = record.Id,
        PatientId = record.PatientId,
        BloodType = record.BloodType,
        Allergies = record.Allergies,
        ChronicDiseases = record.ChronicDiseases,
        MedicalHistory = record.MedicalHistory,
        FamilyMedicalHistory = record.FamilyMedicalHistory,
        Visits = record.Visits.OrderByDescending(x => x.VisitDate).Select(MapVisit).ToList()
    };

    private static MedicalVisitListDto MapVisit(MedicalVisit visit) => new()
    {
        Id = visit.Id,
        AppointmentId = visit.AppointmentId,
        DoctorId = visit.DoctorId,
        DoctorName = visit.Doctor?.FullName,
        VisitDate = visit.VisitDate,
        ChiefComplaint = visit.ChiefComplaint,
        Symptoms = visit.Symptoms,
        ExaminationNotes = visit.ExaminationNotes,
        TreatmentPlan = visit.TreatmentPlan,
        FollowUpNotes = visit.FollowUpNotes,
        Diagnoses = visit.Diagnoses.Select(x => new DiagnosisDto { Id = x.Id, Name = x.Name, Code = x.Code, Description = x.Description, IsPrimary = x.IsPrimary }).ToList(),
        VitalSigns = visit.VitalSigns.Select(x => new VitalSignsDto { Id = x.Id, Temperature = x.Temperature, BloodPressureSystolic = x.BloodPressureSystolic, BloodPressureDiastolic = x.BloodPressureDiastolic, HeartRate = x.HeartRate, RespiratoryRate = x.RespiratoryRate, OxygenSaturation = x.OxygenSaturation, Weight = x.Weight, Height = x.Height }).ToList()
    };
}
