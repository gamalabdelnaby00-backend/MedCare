using MedCare.Application.Common.Interfaces;
using MedCare.Application.Clinics.Interfaces;
using MedCare.Application.Doctors.DTOs;
using MedCare.Application.Doctors.Interfaces;
using MedCare.Domain.Doctors;

namespace MedCare.Application.Doctors.Services;

public class DoctorService(
    IDoctorRepository doctorRepository,
    IBranchRepository branchRepository,
    IUnitOfWork unitOfWork) : IDoctorService
{

    public async Task<DoctorListDto?> GetByIdAsync(Guid id,CancellationToken cancellationToken = default)
    {
        if (id == Guid.Empty)
            throw new ArgumentException("Doctor ID is required.");

        var doctor = await doctorRepository.GetByIdAsync(id, cancellationToken);

        return doctor is null ? null : MapToDto(doctor);
    }

    public async Task<IReadOnlyList<DoctorListDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var doctors = await doctorRepository.GetAllAsync(cancellationToken);

        return doctors.Select(MapToDto).ToList();
    }

    public async Task<IReadOnlyList<DoctorListDto>> GetByBranchAsync(Guid branchId,CancellationToken cancellationToken = default)
    {
        if (branchId == Guid.Empty)
            throw new ArgumentException("Branch ID is required.");

        var branch = await branchRepository.GetByIdAsync(branchId, cancellationToken);

        if (branch is null)
            throw new KeyNotFoundException("Branch was not found.");

        var doctors = await doctorRepository.GetByBranchAsync(branchId, cancellationToken);

        return doctors.Select(MapToDto).ToList();
    }

    public async Task<DoctorListDto> CreateAsync(CreateDoctorDto dto,CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(dto);

        if (string.IsNullOrWhiteSpace(dto.FullName))
            throw new ArgumentException("Doctor name is required.");

        if (dto.SpecialtyId == Guid.Empty || !await doctorRepository.SpecialtyExistsAsync(dto.SpecialtyId, cancellationToken))
            throw new ArgumentException("A valid specialty is required.");

        if (dto.BranchIds is null || dto.BranchIds.Count == 0)
            throw new ArgumentException("At least one branch is required.");

        var branchIds = dto.BranchIds.Distinct().ToList();

        if (branchIds.Any(id => id == Guid.Empty))
            throw new ArgumentException("Invalid branch ID.");

        foreach (var branchId in branchIds)
        {
            var branch = await branchRepository.GetByIdAsync(branchId, cancellationToken);

            if (branch is null)
                throw new KeyNotFoundException($"Branch {branchId} was not found.");

            if (!branch.IsActive)
                throw new InvalidOperationException($"Branch {branch.Name} is inactive.");

            if (!branch.Specialties.Any(x => x.SpecialtyId == dto.SpecialtyId && x.IsActive && x.Specialty.IsActive))
                throw new InvalidOperationException($"Specialty is not enabled for branch {branch.Name}.");
        }

        var doctor = new Doctor
        {
            FullName = dto.FullName.Trim(),
            ProfessionalTitle = Clean(dto.ProfessionalTitle),
            Biography = Clean(dto.Biography),
            PhoneNumber = Clean(dto.PhoneNumber),
            Email = Clean(dto.Email),
            LicenseNumber = Clean(dto.LicenseNumber),
            ProfileImageKey = Clean(dto.ProfileImageKey),
            IsActive = true,
            Specialty = new DoctorSpecialty { SpecialtyId = dto.SpecialtyId },
            Branches = branchIds.Select(branchId => new DoctorBranch
            {
                BranchId = branchId
            }).ToList()
        };

        await doctorRepository.AddAsync(doctor, cancellationToken);

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return MapToDto(doctor);
    }
    public async Task<DoctorListDto> UpdateAsync(Guid id, UpdateDoctorDto dto, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(dto);
        if (id == Guid.Empty)
            throw new ArgumentException("Doctor ID is required.");
        if (string.IsNullOrWhiteSpace(dto.FullName) || dto.FullName.Trim().Length > 250)
            throw new ArgumentException("Doctor name is required and cannot exceed 250 characters.");
        if (dto.SpecialtyId == Guid.Empty || !await doctorRepository.SpecialtyExistsAsync(dto.SpecialtyId, cancellationToken))
            throw new ArgumentException("A valid active specialty is required.");

        var branchIds = (dto.BranchIds ?? []).Distinct().ToList();
        if (dto.IsActive && branchIds.Count == 0)
            throw new ArgumentException("An active doctor must be assigned to at least one branch.");
        if (branchIds.Any(x => x == Guid.Empty))
            throw new ArgumentException("Invalid branch ID.");

        var doctor = await doctorRepository.GetByIdAsync(id, cancellationToken)
            ?? throw new KeyNotFoundException("Doctor was not found.");

        var validBranches = new List<Guid>();
        foreach (var branchId in branchIds)
        {
            var branch = await branchRepository.GetByIdAsync(branchId, cancellationToken)
                ?? throw new KeyNotFoundException($"Branch {branchId} was not found.");
            if (!branch.IsActive && dto.IsActive)
                throw new InvalidOperationException($"Branch {branch.Name} is inactive.");
            if (dto.IsActive && !branch.Specialties.Any(x =>
                x.IsActive && x.SpecialtyId == dto.SpecialtyId && x.Specialty.IsActive))
                throw new InvalidOperationException($"Specialty is not enabled for branch {branch.Name}.");
            validBranches.Add(branchId);
        }

        doctor.FullName = dto.FullName.Trim();
        doctor.ProfessionalTitle = Clean(dto.ProfessionalTitle);
        doctor.Biography = Clean(dto.Biography);
        doctor.PhoneNumber = Clean(dto.PhoneNumber);
        doctor.Email = Clean(dto.Email);
        doctor.LicenseNumber = Clean(dto.LicenseNumber);
        doctor.ProfileImageKey = Clean(dto.ProfileImageKey);
        doctor.IsActive = dto.IsActive;

        if (doctor.Specialty is null)
            doctor.Specialty = new DoctorSpecialty { DoctorId = doctor.Id, SpecialtyId = dto.SpecialtyId };
        else
            doctor.Specialty.SpecialtyId = dto.SpecialtyId;

        var desired = validBranches.ToHashSet();
        foreach (var existing in doctor.Branches.Where(x => !desired.Contains(x.BranchId)).ToList())
            doctor.Branches.Remove(existing);

        var existingIds = doctor.Branches.Select(x => x.BranchId).ToHashSet();
        foreach (var branchId in desired.Except(existingIds))
            doctor.Branches.Add(new DoctorBranch { DoctorId = doctor.Id, BranchId = branchId });

        doctor.UpdatedAt = DateTime.UtcNow;
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return MapToDto(doctor);
    }

    private static DoctorListDto MapToDto(Doctor doctor)
    {
        return new DoctorListDto
        {
            Id = doctor.Id,
            FullName = doctor.FullName,
            ProfessionalTitle = doctor.ProfessionalTitle,
            PhoneNumber = doctor.PhoneNumber,
            Email = doctor.Email,
            IsActive = doctor.IsActive,
            BranchIds = doctor.Branches.Select(x => x.BranchId).ToList(),
            SpecialtyId = doctor.Specialty?.SpecialtyId ?? Guid.Empty,
            SpecialtyName = doctor.Specialty?.Specialty?.Name
        };
    }
    private static string? Clean(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }
}