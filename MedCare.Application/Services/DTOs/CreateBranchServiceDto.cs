namespace MedCare.Application.Services.DTOs;
public class CreateBranchServiceDto
{
    public Guid BranchId { get; set; }
    public Guid ClinicServiceId { get; set; }
    public decimal Price { get; set; }
    public int DurationMinutes { get; set; }
}