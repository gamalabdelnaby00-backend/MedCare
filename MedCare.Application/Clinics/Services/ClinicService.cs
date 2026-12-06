using MedCare.Application.Clinics.DTOs;
using MedCare.Application.Clinics.Interfaces;
using MedCare.Application.Common.Interfaces;
using MedCare.Domain.Clinics;

namespace MedCare.Application.Clinics.Services;

public class ClinicService : IClinicService
{
    private readonly IClinicRepository _clinicRepository;
    private readonly IUnitOfWork _unitOfWork;

    public ClinicService(IClinicRepository clinicRepository,IUnitOfWork unitOfWork)
    {
        _clinicRepository = clinicRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<ClinicListDto?> GetByIdAsync(Guid id,CancellationToken cancellationToken = default)
    {
        if (id == Guid.Empty)
            throw new ArgumentException("Clinic ID is required.");

        var clinic = await _clinicRepository.GetByIdAsync(id,cancellationToken);

        return clinic is null ? null : MapToDto(clinic);
    }
    public async Task<IReadOnlyList<ClinicListDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var clinics = await _clinicRepository.GetAllAsync(cancellationToken);

        return clinics.Select(MapToDto).ToList();
    }

    public async Task<ClinicListDto> CreateAsync(CreateClinicDto dto,CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(dto);

        if (string.IsNullOrWhiteSpace(dto.Name))
            throw new ArgumentException("Clinic name is required.");

        var clinic = new Clinic
        {
            Name = dto.Name.Trim(),
            Description = Clean(dto.Description),
            PhoneNumber = Clean(dto.PhoneNumber),
            Email = Clean(dto.Email),
            IsActive = true
        };

        await _clinicRepository.AddAsync(clinic,cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return MapToDto(clinic);
    }
    private static ClinicListDto MapToDto(Clinic clinic)
    {
        return new ClinicListDto
        {
            Id = clinic.Id,
            Name = clinic.Name,
            Description = clinic.Description,
            PhoneNumber = clinic.PhoneNumber,
            Email = clinic.Email,
            IsActive = clinic.IsActive
        };
    }
    private static string? Clean(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }
}