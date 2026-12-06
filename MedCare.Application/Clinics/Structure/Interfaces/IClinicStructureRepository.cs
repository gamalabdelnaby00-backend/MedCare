using MedCare.Domain.Clinics;

namespace MedCare.Application.Clinics.Structure.Interfaces;

public interface IClinicStructureRepository
{
    Task<bool> ClinicExistsAsync(Guid clinicId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Department>> GetDepartmentsAsync(Guid clinicId, CancellationToken cancellationToken = default);
    Task<Department?> GetDepartmentAsync(Guid id, CancellationToken cancellationToken = default);
    Task<bool> DepartmentNameExistsAsync(Guid clinicId, string name, CancellationToken cancellationToken = default);
    Task AddDepartmentAsync(Department department, CancellationToken cancellationToken = default);
    Task<bool> DepartmentHasActiveDoctorsAsync(Guid departmentId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Specialty>> GetSpecialtiesAsync(Guid clinicId, CancellationToken cancellationToken = default);
    Task<Specialty?> GetSpecialtyAsync(Guid id, CancellationToken cancellationToken = default);
    Task<bool> SpecialtyNameExistsAsync(Guid clinicId, string name, CancellationToken cancellationToken = default);
    Task AddSpecialtyAsync(Specialty specialty, CancellationToken cancellationToken = default);
    Task<bool> SpecialtyHasActiveDoctorsAsync(Guid specialtyId, CancellationToken cancellationToken = default);
}
