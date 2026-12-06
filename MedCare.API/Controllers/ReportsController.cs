using System.Security.Claims;
using MedCare.Application.Reports.DTOs;
using MedCare.Application.Reports.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MedCare.API.Controllers;

[ApiController]
[Route("api/reports")]
[Authorize(Policy = "Reports.View")]
public sealed class ReportsController(IReportService reportService) : ControllerBase
{
    [HttpGet("dashboard")]
    public async Task<IActionResult> GetDashboard(
        [FromQuery] ReportFilterDto filter,
        CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
            return Unauthorized();

        return Ok(await reportService.GetDashboardAsync(userId, filter, cancellationToken));
    }

    [HttpGet("appointments/statuses")]
    public async Task<IActionResult> GetAppointmentStatuses(
        [FromQuery] ReportFilterDto filter,
        CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
            return Unauthorized();

        return Ok(await reportService.GetAppointmentStatusesAsync(userId, filter, cancellationToken));
    }

    [HttpGet("revenue")]
    public async Task<IActionResult> GetRevenue(
        [FromQuery] ReportFilterDto filter,
        CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
            return Unauthorized();

        return Ok(await reportService.GetRevenueAsync(userId, filter, cancellationToken));
    }

    [HttpGet("doctors/performance")]
    public async Task<IActionResult> GetDoctorPerformance(
        [FromQuery] ReportFilterDto filter,
        CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
            return Unauthorized();

        return Ok(await reportService.GetDoctorPerformanceAsync(userId, filter, cancellationToken));
    }

    [HttpGet("services/performance")]
    public async Task<IActionResult> GetServicePerformance(
        [FromQuery] ReportFilterDto filter,
        CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
            return Unauthorized();

        return Ok(await reportService.GetServicePerformanceAsync(userId, filter, cancellationToken));
    }

    [HttpGet("patients/trend")]
    public async Task<IActionResult> GetPatientTrend(
        [FromQuery] ReportFilterDto filter,
        CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
            return Unauthorized();

        return Ok(await reportService.GetPatientTrendAsync(userId, filter, cancellationToken));
    }

    private bool TryGetUserId(out Guid userId) =>
        Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out userId);
}
