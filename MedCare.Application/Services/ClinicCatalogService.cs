using MedCare.Application.Common.Interfaces;
using MedCare.Application.Services.DTOs;
using MedCare.Application.Services.Interfaces;
using ClinicServiceEntity = MedCare.Domain.Services.ClinicService;

namespace MedCare.Application.Services;

public class ClinicCatalogService : IClinicCatalogService
{
    private readonly IClinicServiceRepository _repository;
    private readonly IUnitOfWork _unitOfWork;

    public ClinicCatalogService(IClinicServiceRepository repository,IUnitOfWork unitOfWork)
    {
        _repository = repository;
        _unitOfWork = unitOfWork;
    }

    public async Task<ClinicServiceListDto?> GetByIdAsync(Guid id,CancellationToken cancellationToken = default)
    {
        if (id == Guid.Empty)
            throw new ArgumentException("Service ID is required.");

        var service = await _repository.GetByIdAsync(id, cancellationToken);

        return service is null ? null : MapToDto(service);
    }

    public async Task<IReadOnlyList<ClinicServiceListDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var services = await _repository.GetAllAsync(cancellationToken);

        return services.Select(MapToDto).ToList();
    }

    public async Task<ClinicServiceListDto> CreateAsync(CreateClinicServiceDto dto,CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(dto);

        if (string.IsNullOrWhiteSpace(dto.Name))
            throw new ArgumentException("Service name is required.");

        if (dto.Name.Trim().Length > 200)
            throw new ArgumentException("Service name cannot exceed 200 characters.");

        if (dto.DefaultDurationMinutes <= 0 || dto.DefaultDurationMinutes > 1440)
        {
            throw new ArgumentException("Service duration must be between 1 and 1440 minutes.");
        }

        var service = new ClinicServiceEntity
        {
            Name = dto.Name.Trim(),
            Description = Clean(dto.Description),
            DefaultDurationMinutes = dto.DefaultDurationMinutes,
            IsActive = true
        };

        await _repository.AddAsync(service, cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return MapToDto(service);
    }

    private static ClinicServiceListDto MapToDto(ClinicServiceEntity service)
    {
        return new ClinicServiceListDto
        {
            Id = service.Id,
            Name = service.Name,
            Description = service.Description,
            DefaultDurationMinutes = service.DefaultDurationMinutes,
            IsActive = service.IsActive
        };
    }

    private static string? Clean(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }
}