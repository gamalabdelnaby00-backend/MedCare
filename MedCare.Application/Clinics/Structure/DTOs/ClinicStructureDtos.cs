namespace MedCare.Application.Clinics.Structure.DTOs;

public class ClinicDepartmentDto
{
    public Guid Id { get; set; }
    public Guid ClinicId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public bool IsActive { get; set; }
}

public class ClinicSpecialtyDto
{
    public Guid Id { get; set; }
    public Guid DepartmentId { get; set; }
    public string DepartmentName { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public bool IsActive { get; set; }
}

public class CreateDepartmentDto
{
    public Guid ClinicId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
}

public class CreateSpecialtyDto
{
    public Guid DepartmentId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
}

public class SetActiveStatusDto
{
    public bool IsActive { get; set; }
}

public class SeedDefaultsRequestDto
{
    public Guid ClinicId { get; set; }
}

public class SeedDefaultsResultDto
{
    public int DepartmentsAdded { get; set; }
    public int SpecialtiesAdded { get; set; }
    /// <summary>Specialties not added because the name already exists or its department is inactive.</summary>
    public int SpecialtiesSkipped { get; set; }
}
