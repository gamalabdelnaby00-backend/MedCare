using MedCare.Application.Clinics.Structure.DTOs;

namespace MedCare.Application.Clinics.Structure.Interfaces;

/// <summary>Clinic → Department → Specialty. Specialties are then enabled per branch and assigned to doctors.</summary>
public interface IClinicStructureService
{
    Task<IReadOnlyList<ClinicDepartmentDto>> GetDepartmentsAsync(Guid clinicId, CancellationToken cancellationToken = default);
    Task<ClinicDepartmentDto> CreateDepartmentAsync(CreateDepartmentDto dto, CancellationToken cancellationToken = default);
    Task<ClinicDepartmentDto> SetDepartmentActiveAsync(Guid id, bool isActive, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ClinicSpecialtyDto>> GetSpecialtiesAsync(Guid clinicId, CancellationToken cancellationToken = default);
    Task<ClinicSpecialtyDto> CreateSpecialtyAsync(CreateSpecialtyDto dto, CancellationToken cancellationToken = default);
    Task<ClinicSpecialtyDto> SetSpecialtyActiveAsync(Guid id, bool isActive, CancellationToken cancellationToken = default);

    /// <summary>Adds the starter departments/specialties that do not exist yet. Safe to run more than once.</summary>
    Task<SeedDefaultsResultDto> SeedDefaultsAsync(Guid clinicId, CancellationToken cancellationToken = default);
}
