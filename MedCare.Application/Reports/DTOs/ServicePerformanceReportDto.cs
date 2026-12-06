namespace MedCare.Application.Reports.DTOs;

public sealed record ServicePerformanceReportDto(
    Guid ServiceId,
    string ServiceName,
    int TotalAppointments,
    int CompletedAppointments,
    decimal CompletedServiceValue);
