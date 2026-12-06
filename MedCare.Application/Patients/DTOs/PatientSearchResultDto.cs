namespace MedCare.Application.Patients.DTOs;

public class PatientSearchResultDto
{
    public IReadOnlyList<PatientListDto> Items { get; set; } = new List<PatientListDto>();
    public int TotalCount { get; set; }
    public int PageNumber { get; set; }
    public int PageSize { get; set; }
    public int TotalPages => PageSize > 0 ? (int)Math.Ceiling((double)TotalCount / PageSize) : 0;
    public bool HasPreviousPage => PageNumber > 1;
    public bool HasNextPage => PageNumber < TotalPages;
}
