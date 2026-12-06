namespace MedCare.Application.Reports.DTOs;

public sealed record DashboardReportDto(
    int TotalAppointments,
    int PendingAppointments,
    int ConfirmedAppointments,
    int CompletedAppointments,
    int CancelledAppointments,
    int NoShowAppointments,
    int PatientsServed,
    int NewPatients,
    decimal GrossRevenue,
    decimal Refunds,
    decimal NetRevenue);
