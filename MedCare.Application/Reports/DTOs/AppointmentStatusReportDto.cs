namespace MedCare.Application.Reports.DTOs;

public sealed record AppointmentStatusReportDto(
    int Status,
    string StatusName,
    int Count);
