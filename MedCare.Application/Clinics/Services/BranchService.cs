using MedCare.Application.Clinics.DTOs;
using MedCare.Application.Clinics.Interfaces;
using MedCare.Domain.Clinics;
using MedCare.Application.Common.Interfaces;

namespace MedCare.Application.Clinics.Services;

public class BranchService : IBranchService
{
    private readonly IBranchRepository _branchRepository;
    private readonly IClinicRepository _clinicRepository;
    private readonly IUnitOfWork _unitOfWork;

    public BranchService(IBranchRepository branchRepository,IClinicRepository clinicRepository,IUnitOfWork unitOfWork)
    {
        _branchRepository = branchRepository;
        _clinicRepository = clinicRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<BranchListDto?> GetByIdAsync(Guid id,CancellationToken cancellationToken = default)
    {
        if (id == Guid.Empty)
            throw new ArgumentException("Branch ID is required.");

        var branch = await _branchRepository.GetByIdAsync(id, cancellationToken);

        return branch is null ? null : MapToDto(branch);
    }

    public async Task<IReadOnlyList<BranchListDto>> GetByClinicAsync(Guid clinicId,CancellationToken cancellationToken = default)
    {
        if (clinicId == Guid.Empty)
            throw new ArgumentException("Clinic ID is required.");

        var clinic = await _clinicRepository.GetByIdAsync(clinicId, cancellationToken);

        if (clinic is null)
            throw new KeyNotFoundException("Clinic was not found.");

        var branches = await _branchRepository.GetByClinicAsync(clinicId, cancellationToken);

        return branches.Select(MapToDto).ToList();
    }

    public async Task<BranchListDto> CreateAsync(CreateBranchDto dto,CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(dto);

        if (dto.ClinicId == Guid.Empty)
            throw new ArgumentException("Clinic ID is required.");

        if (string.IsNullOrWhiteSpace(dto.Name))
            throw new ArgumentException("Branch name is required.");

        var clinic = await _clinicRepository.GetByIdAsync(dto.ClinicId, cancellationToken);

        if (clinic is null)
            throw new KeyNotFoundException("Clinic was not found.");

        if (!clinic.IsActive)
            throw new InvalidOperationException("Cannot add a branch to an inactive clinic.");

        var branch = new Branch
        {
            ClinicId = dto.ClinicId,
            Name = dto.Name.Trim(),
            Address = Clean(dto.Address),
            PhoneNumber = Clean(dto.PhoneNumber),
            City = Clean(dto.City),
            Notes = Clean(dto.Notes),
            IsActive = true
        };

        await _branchRepository.AddAsync(branch, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return MapToDto(branch);
    }

    public async Task<IReadOnlyList<BranchSpecialtyDto>> GetSpecialtiesAsync(Guid branchId,CancellationToken cancellationToken = default)
    {
        if (branchId == Guid.Empty)
            throw new ArgumentException("Branch ID is required.");

        var branch = await _branchRepository.GetByIdAsync(branchId,cancellationToken);
        if (branch is null)
            throw new KeyNotFoundException("Branch was not found.");

        var specialties = await _branchRepository.GetSpecialtiesAsync(branchId,cancellationToken);
        return specialties.Select(MapBranchSpecialtyToDto).ToList();
    }

    public async Task<BranchSpecialtyDto> AddSpecialtyAsync(Guid branchId,Guid specialtyId,CancellationToken cancellationToken = default)
    {
        if (branchId == Guid.Empty || specialtyId == Guid.Empty)
            throw new ArgumentException("Branch ID and specialty ID are required.");

        var branch = await _branchRepository.GetByIdAsync(branchId,cancellationToken)
            ?? throw new KeyNotFoundException("Branch was not found.");
        if (!branch.IsActive)
            throw new InvalidOperationException("Cannot add a specialty to an inactive branch.");

        var specialty = await _branchRepository.GetSpecialtyByIdAsync(specialtyId,cancellationToken)
            ?? throw new KeyNotFoundException("Specialty was not found.");
        if (!specialty.IsActive || specialty.Department is null || !specialty.Department.IsActive)
            throw new InvalidOperationException("Cannot add an inactive specialty to a branch.");
        if (specialty.Department.ClinicId != branch.ClinicId)
            throw new InvalidOperationException("The specialty does not belong to this clinic.");

        var existing = await _branchRepository.GetBranchSpecialtyAsync(branchId,specialtyId,cancellationToken);
        if (existing is not null)
        {
            if (existing.IsActive)
                throw new InvalidOperationException("This specialty is already enabled for the branch.");

            existing.IsActive = true;
            await _unitOfWork.SaveChangesAsync(cancellationToken);
            return MapBranchSpecialtyToDto(existing);
        }

        var branchSpecialty = new BranchSpecialty
        {
            BranchId = branchId,
            SpecialtyId = specialtyId,
            IsActive = true
        };

        await _branchRepository.AddSpecialtyAsync(branchSpecialty,cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return new BranchSpecialtyDto
        {
            BranchId = branchId,
            SpecialtyId = specialtyId,
            SpecialtyName = specialty.Name,
            IsActive = true
        };
    }

    public async Task<BranchSpecialtyDto> SetSpecialtyActiveAsync(Guid branchId,Guid specialtyId,bool isActive,CancellationToken cancellationToken = default)
    {
        if (branchId == Guid.Empty || specialtyId == Guid.Empty)
            throw new ArgumentException("Branch ID and specialty ID are required.");

        var branchSpecialty = await _branchRepository.GetBranchSpecialtyAsync(branchId,specialtyId,cancellationToken)
            ?? throw new KeyNotFoundException("The specialty is not assigned to this branch.");

        if (!isActive && await _branchRepository.HasDoctorsWithSpecialtyAsync(branchId,specialtyId,cancellationToken))
            throw new InvalidOperationException("Cannot disable a specialty while doctors with this specialty are assigned to the branch.");

        branchSpecialty.IsActive = isActive;
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return MapBranchSpecialtyToDto(branchSpecialty);
    }

    private static BranchSpecialtyDto MapBranchSpecialtyToDto(BranchSpecialty item)
    {
        return new BranchSpecialtyDto
        {
            BranchId = item.BranchId,
            SpecialtyId = item.SpecialtyId,
            SpecialtyName = item.Specialty?.Name ?? string.Empty,
            IsActive = item.IsActive
        };
    }

    private static BranchListDto MapToDto(Branch branch)
    {
        return new BranchListDto
        {
            Id = branch.Id,
            ClinicId = branch.ClinicId,
            Name = branch.Name,
            Address = branch.Address,
            PhoneNumber = branch.PhoneNumber,
            City = branch.City,
            IsActive = branch.IsActive
        };
    }
    private static string? Clean(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }
}