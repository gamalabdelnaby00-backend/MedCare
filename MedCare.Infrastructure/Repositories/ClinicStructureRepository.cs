using MedCare.Application.Clinics.Structure.Interfaces;
using MedCare.Domain.Clinics;
using MedCare.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace MedCare.Infrastructure.Repositories;

public class ClinicStructureRepository : IClinicStructureRepository
{
    private readonly MedCareDbContext _context;

    public ClinicStructureRepository(MedCareDbContext context)
    {
        _context = context;
    }

    public Task<bool> ClinicExistsAsync(Guid clinicId, CancellationToken cancellationToken = default)
        => _context.Clinics.AnyAsync(x => x.Id == clinicId && x.IsActive, cancellationToken);

    public async Task<IReadOnlyList<Department>> GetDepartmentsAsync(Guid clinicId, CancellationToken cancellationToken = default)
        => await _context.Departments.AsNoTracking()
            .Where(x => x.ClinicId == clinicId)
            .OrderBy(x => x.Name)
            .ToListAsync(cancellationToken);

    public Task<Department?> GetDepartmentAsync(Guid id, CancellationToken cancellationToken = default)
        => _context.Departments.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

    public Task<bool> DepartmentNameExistsAsync(Guid clinicId, string name, CancellationToken cancellationToken = default)
        => _context.Departments.AnyAsync(x => x.ClinicId == clinicId && x.Name.ToLower() == name.ToLower(), cancellationToken);

    public async Task AddDepartmentAsync(Department department, CancellationToken cancellationToken = default)
        => await _context.Departments.AddAsync(department, cancellationToken);

    public Task<bool> DepartmentHasActiveDoctorsAsync(Guid departmentId, CancellationToken cancellationToken = default)
        => _context.Doctors.AnyAsync(x => x.IsActive && x.Specialty != null && x.Specialty.Specialty.DepartmentId == departmentId, cancellationToken);

    public async Task<IReadOnlyList<Specialty>> GetSpecialtiesAsync(Guid clinicId, CancellationToken cancellationToken = default)
        => await _context.Specialties.AsNoTracking()
            .Include(x => x.Department)
            .Where(x => x.Department.ClinicId == clinicId)
            .OrderBy(x => x.Department.Name)
            .ThenBy(x => x.Name)
            .ToListAsync(cancellationToken);

    public Task<Specialty?> GetSpecialtyAsync(Guid id, CancellationToken cancellationToken = default)
        => _context.Specialties.Include(x => x.Department).FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

    public Task<bool> SpecialtyNameExistsAsync(Guid clinicId, string name, CancellationToken cancellationToken = default)
        => _context.Specialties.AnyAsync(x => x.Department.ClinicId == clinicId && x.Name.ToLower() == name.ToLower(), cancellationToken);

    public async Task AddSpecialtyAsync(Specialty specialty, CancellationToken cancellationToken = default)
        => await _context.Specialties.AddAsync(specialty, cancellationToken);

    public Task<bool> SpecialtyHasActiveDoctorsAsync(Guid specialtyId, CancellationToken cancellationToken = default)
        => _context.Doctors.AnyAsync(x => x.IsActive && x.Specialty != null && x.Specialty.SpecialtyId == specialtyId, cancellationToken);
}
