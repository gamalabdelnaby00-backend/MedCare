namespace MedCare.Application.Administration.DTOs;
public sealed class CreateRoleDto
{
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
}
