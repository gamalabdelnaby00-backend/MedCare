using MedCare.Domain.Patients;

namespace MedCare.Application.Appointments.DTOs;

/// <summary>
/// Public booking request. Patients do not need an account; the system matches
/// an existing patient by phone number or creates a new patient profile.
/// </summary>
public sealed class CreatePublicAppointmentDto
{
    public string FullName { get; set; } = string.Empty;
    public string PhoneNumber { get; set; } = string.Empty;
    public string? Email { get; set; }
    public PatientGender Gender { get; set; } = PatientGender.Unknown;
    public Guid BranchId { get; set; }
    public Guid DoctorId { get; set; }
    public Guid BranchServiceId { get; set; }
    public DateTime StartAt { get; set; }
    public string? VisitReason { get; set; }
}
