using System.ComponentModel.DataAnnotations;
using MedCare.Domain.Patients;

namespace MedCare.Application.PublicPortal.DTOs;

public sealed class PublicBookingRequestDto
{
    [Required, StringLength(150, MinimumLength = 3)]
    public string PatientName { get; set; } = string.Empty;

    [Required, Phone, StringLength(30)]
    public string PhoneNumber { get; set; } = string.Empty;

    [EmailAddress, StringLength(200)]
    public string? Email { get; set; }

    public PatientGender Gender { get; set; } = PatientGender.Unknown;

    public DateTime? DateOfBirth { get; set; }

    [Required]
    public Guid BranchId { get; set; }

    [Required]
    public Guid DoctorId { get; set; }

    [Required]
    public Guid BranchServiceId { get; set; }

    [Required]
    public DateTime StartAt { get; set; }

    [StringLength(1000)]
    public string? VisitReason { get; set; }
}
