namespace MedCare.Application.Administration.DTOs;
public sealed class ManagedUserDto
{
    public Guid Id { get; set; }
    public string UserName { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string? Email { get; set; }
    public string? PhoneNumber { get; set; }
    public bool IsActive { get; set; }
    public bool IsLocked { get; set; }
    public List<string> Roles { get; set; } = [];
    public Guid? DoctorId { get; set; }
    public string? DoctorName { get; set; }
    public List<Guid> BranchIds { get; set; } = [];
    public List<string> Branches { get; set; } = [];
}
