namespace MedCare.Application.Reports.DTOs;

public sealed class ReportFilterDto
{
    public Guid BranchId { get; set; }
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
}
