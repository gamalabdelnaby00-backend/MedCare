namespace MedCare.Application.Reports.DTOs;

public sealed record DoctorPerformanceReportDto(
    Guid DoctorId,
    string DoctorName,
    int TotalAppointments,
    int CompletedAppointments,
    int CancelledAppointments,
    decimal CompletedServiceValue);
