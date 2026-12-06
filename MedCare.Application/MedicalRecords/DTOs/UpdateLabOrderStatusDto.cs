using MedCare.Domain.MedicalRecords;

namespace MedCare.Application.MedicalRecords.DTOs;

public sealed class UpdateLabOrderStatusDto
{
    public LabOrderStatus Status { get; set; }
}
