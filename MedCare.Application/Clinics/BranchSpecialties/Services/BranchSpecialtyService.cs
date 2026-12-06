using MedCare.Application.Clinics.BranchSpecialties.DTOs;
using MedCare.Application.Clinics.BranchSpecialties.Interfaces;
using MedCare.Application.Common.Interfaces;
using MedCare.Domain.Clinics;

namespace MedCare.Application.Clinics.BranchSpecialties.Services;

public class BranchSpecialtyService : IBranchSpecialtyService
{
    private readonly IBranchSpecialtyRepository _repository;
    private readonly IUnitOfWork _unitOfWork;

    public BranchSpecialtyService(IBranchSpecialtyRepository repository, IUnitOfWork unitOfWork)
    {
        _repository = repository;
        _unitOfWork = unitOfWork;
    }

    public async Task<IReadOnlyList<BranchSpecialtyDto>> GetByBranchAsync(Guid branchId, CancellationToken cancellationToken = default)
    {
        if (branchId == Guid.Empty) throw new ArgumentException("Branch ID is required.");
        if (await _repository.GetBranchAsync(branchId, cancellationToken) is null)
            throw new KeyNotFoundException("Branch was not found.");
        return Map(await _repository.GetByBranchAsync(branchId, cancellationToken));
    }

    public async Task<IReadOnlyList<BranchSpecialtyDto>> SetForBranchAsync(Guid branchId, SetBranchSpecialtiesDto dto, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(dto);
        if (branchId == Guid.Empty) throw new ArgumentException("Branch ID is required.");
        var branch = await _repository.GetBranchAsync(branchId, cancellationToken)
            ?? throw new KeyNotFoundException("Branch was not found.");
        if (!branch.IsActive) throw new InvalidOperationException("Cannot configure specialties for an inactive branch.");

        var ids = (dto.SpecialtyIds ?? new List<Guid>()).Distinct().ToList();
        if (ids.Any(x => x == Guid.Empty)) throw new ArgumentException("Specialty IDs cannot contain an empty value.");

        var specialties = await _repository.GetSpecialtiesAsync(ids, cancellationToken);
        if (specialties.Count != ids.Count)
            throw new KeyNotFoundException("One or more specialties were not found.");
        if (specialties.Any(x => x.Department.ClinicId != branch.ClinicId))
            throw new InvalidOperationException("A branch can only enable specialties belonging to its clinic.");
        if (specialties.Any(x => !x.IsActive || !x.Department.IsActive))
            throw new InvalidOperationException("Inactive specialties or departments cannot be enabled for a branch.");

        await _repository.ReplaceForBranchAsync(branchId, ids, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return Map(await _repository.GetByBranchAsync(branchId, cancellationToken));
    }

    private static IReadOnlyList<BranchSpecialtyDto> Map(IEnumerable<BranchSpecialty> rows) => rows
        .OrderBy(x => x.Specialty.Department.Name).ThenBy(x => x.Specialty.Name)
        .Select(x => new BranchSpecialtyDto
        {
            BranchId = x.BranchId,
            SpecialtyId = x.SpecialtyId,
            SpecialtyName = x.Specialty.Name,
            DepartmentId = x.Specialty.DepartmentId,
            DepartmentName = x.Specialty.Department.Name
        }).ToList();
}
