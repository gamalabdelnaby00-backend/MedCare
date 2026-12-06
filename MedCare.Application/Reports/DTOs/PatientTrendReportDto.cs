namespace MedCare.Application.Reports.DTOs;

public sealed record PatientTrendReportDto(
    int Year,
    int Month,
    int PatientsCount,
    int AppointmentsCount);
