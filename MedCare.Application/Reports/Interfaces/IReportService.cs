using MedCare.Application.Reports.DTOs;

namespace MedCare.Application.Reports.Interfaces;

public interface IReportService
{
    Task<DashboardReportDto> GetDashboardAsync(Guid userId, ReportFilterDto filter, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<AppointmentStatusReportDto>> GetAppointmentStatusesAsync(Guid userId, ReportFilterDto filter, CancellationToken cancellationToken = default);
    Task<RevenueReportDto> GetRevenueAsync(Guid userId, ReportFilterDto filter, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<DoctorPerformanceReportDto>> GetDoctorPerformanceAsync(Guid userId, ReportFilterDto filter, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ServicePerformanceReportDto>> GetServicePerformanceAsync(Guid userId, ReportFilterDto filter, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<PatientTrendReportDto>> GetPatientTrendAsync(Guid userId, ReportFilterDto filter, CancellationToken cancellationToken = default);
}
