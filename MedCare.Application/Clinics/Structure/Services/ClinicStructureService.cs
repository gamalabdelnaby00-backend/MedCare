using MedCare.Application.Clinics.Structure.DTOs;
using MedCare.Application.Clinics.Structure.Interfaces;
using MedCare.Application.Common.Interfaces;
using MedCare.Domain.Clinics;

namespace MedCare.Application.Clinics.Structure.Services;

public class ClinicStructureService : IClinicStructureService
{
    private const int MaxNameLength = 200;
    private const int MaxDescriptionLength = 1000;

    private readonly IClinicStructureRepository _repository;
    private readonly IUnitOfWork _unitOfWork;

    public ClinicStructureService(IClinicStructureRepository repository, IUnitOfWork unitOfWork)
    {
        _repository = repository;
        _unitOfWork = unitOfWork;
    }

    public async Task<IReadOnlyList<ClinicDepartmentDto>> GetDepartmentsAsync(Guid clinicId, CancellationToken cancellationToken = default)
    {
        if (clinicId == Guid.Empty) throw new ArgumentException("Clinic id is required.");
        var departments = await _repository.GetDepartmentsAsync(clinicId, cancellationToken);
        return departments.Select(MapDepartment).ToList();
    }

    public async Task<ClinicDepartmentDto> CreateDepartmentAsync(CreateDepartmentDto dto, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(dto);
        if (dto.ClinicId == Guid.Empty) throw new ArgumentException("Clinic id is required.");
        var name = CleanName(dto.Name, "Department name");
        var description = CleanDescription(dto.Description);

        if (!await _repository.ClinicExistsAsync(dto.ClinicId, cancellationToken))
            throw new KeyNotFoundException("Clinic was not found.");
        if (await _repository.DepartmentNameExistsAsync(dto.ClinicId, name, cancellationToken))
            throw new InvalidOperationException("A department with this name already exists.");

        var department = new Department { ClinicId = dto.ClinicId, Name = name, Description = description, IsActive = true };
        await _repository.AddDepartmentAsync(department, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return MapDepartment(department);
    }

    public async Task<ClinicDepartmentDto> SetDepartmentActiveAsync(Guid id, bool isActive, CancellationToken cancellationToken = default)
    {
        var department = await _repository.GetDepartmentAsync(id, cancellationToken)
            ?? throw new KeyNotFoundException("Department was not found.");

        if (!isActive && await _repository.DepartmentHasActiveDoctorsAsync(id, cancellationToken))
            throw new InvalidOperationException("Cannot deactivate a department whose specialties are assigned to active doctors.");

        department.IsActive = isActive;
        department.UpdatedAt = DateTime.UtcNow;
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return MapDepartment(department);
    }

    public async Task<IReadOnlyList<ClinicSpecialtyDto>> GetSpecialtiesAsync(Guid clinicId, CancellationToken cancellationToken = default)
    {
        if (clinicId == Guid.Empty) throw new ArgumentException("Clinic id is required.");
        var specialties = await _repository.GetSpecialtiesAsync(clinicId, cancellationToken);
        return specialties.Select(MapSpecialty).ToList();
    }

    public async Task<ClinicSpecialtyDto> CreateSpecialtyAsync(CreateSpecialtyDto dto, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(dto);
        if (dto.DepartmentId == Guid.Empty) throw new ArgumentException("Department id is required.");
        var name = CleanName(dto.Name, "Specialty name");
        var description = CleanDescription(dto.Description);

        var department = await _repository.GetDepartmentAsync(dto.DepartmentId, cancellationToken)
            ?? throw new KeyNotFoundException("Department was not found.");
        if (!department.IsActive)
            throw new InvalidOperationException("Cannot add a specialty to an inactive department.");
        if (await _repository.SpecialtyNameExistsAsync(department.ClinicId, name, cancellationToken))
            throw new InvalidOperationException("A specialty with this name already exists.");

        // Added through the repository (explicit Add), not through department.Specialties.
        var specialty = new Specialty { DepartmentId = department.Id, Name = name, Description = description, IsActive = true };
        await _repository.AddSpecialtyAsync(specialty, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        specialty.Department = department;
        return MapSpecialty(specialty);
    }

    public async Task<ClinicSpecialtyDto> SetSpecialtyActiveAsync(Guid id, bool isActive, CancellationToken cancellationToken = default)
    {
        var specialty = await _repository.GetSpecialtyAsync(id, cancellationToken)
            ?? throw new KeyNotFoundException("Specialty was not found.");

        if (!isActive && await _repository.SpecialtyHasActiveDoctorsAsync(id, cancellationToken))
            throw new InvalidOperationException("Cannot deactivate a specialty that is assigned to active doctors.");

        specialty.IsActive = isActive;
        specialty.UpdatedAt = DateTime.UtcNow;
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return MapSpecialty(specialty);
    }

    public async Task<SeedDefaultsResultDto> SeedDefaultsAsync(Guid clinicId, CancellationToken cancellationToken = default)
    {
        if (clinicId == Guid.Empty) throw new ArgumentException("Clinic id is required.");
        if (!await _repository.ClinicExistsAsync(clinicId, cancellationToken))
            throw new KeyNotFoundException("Clinic was not found.");

        var departments = (await _repository.GetDepartmentsAsync(clinicId, cancellationToken))
            .GroupBy(x => x.Name.Trim().ToLowerInvariant())
            .ToDictionary(g => g.Key, g => g.First());
        var existingSpecialties = (await _repository.GetSpecialtiesAsync(clinicId, cancellationToken))
            .Select(x => x.Name.Trim().ToLowerInvariant())
            .ToHashSet();

        var result = new SeedDefaultsResultDto();

        foreach (var (departmentName, specialtyNames) in ClinicStructureDefaults.Items)
        {
            var key = departmentName.ToLowerInvariant();
            if (!departments.TryGetValue(key, out var department))
            {
                department = new Department { ClinicId = clinicId, Name = departmentName, IsActive = true };
                await _repository.AddDepartmentAsync(department, cancellationToken);
                departments[key] = department;
                result.DepartmentsAdded++;
            }

            foreach (var specialtyName in specialtyNames)
            {
                // An administrator may have deliberately deactivated the department; do not add under it.
                if (!department.IsActive || !existingSpecialties.Add(specialtyName.ToLowerInvariant()))
                {
                    result.SpecialtiesSkipped++;
                    continue;
                }

                await _repository.AddSpecialtyAsync(new Specialty { DepartmentId = department.Id, Name = specialtyName, IsActive = true }, cancellationToken);
                result.SpecialtiesAdded++;
            }
        }

        if (result.DepartmentsAdded > 0 || result.SpecialtiesAdded > 0)
            await _unitOfWork.SaveChangesAsync(cancellationToken);

        return result;
    }

    private static string CleanName(string? value, string label)
    {
        var name = value?.Trim();
        if (string.IsNullOrEmpty(name)) throw new ArgumentException($"{label} is required.");
        if (name.Length > MaxNameLength) throw new ArgumentException($"{label} cannot exceed {MaxNameLength} characters.");
        return name;
    }

    private static string? CleanDescription(string? value)
    {
        var description = value?.Trim();
        if (string.IsNullOrEmpty(description)) return null;
        if (description.Length > MaxDescriptionLength) throw new ArgumentException($"Description cannot exceed {MaxDescriptionLength} characters.");
        return description;
    }

    private static ClinicDepartmentDto MapDepartment(Department department) => new()
    {
        Id = department.Id,
        ClinicId = department.ClinicId,
        Name = department.Name,
        Description = department.Description,
        IsActive = department.IsActive
    };

    private static ClinicSpecialtyDto MapSpecialty(Specialty specialty) => new()
    {
        Id = specialty.Id,
        DepartmentId = specialty.DepartmentId,
        DepartmentName = specialty.Department?.Name ?? string.Empty,
        Name = specialty.Name,
        Description = specialty.Description,
        IsActive = specialty.IsActive
    };
}
