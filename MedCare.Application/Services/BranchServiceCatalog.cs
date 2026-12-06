using MedCare.Application.Clinics.Interfaces;
using MedCare.Application.Common.Interfaces;
using MedCare.Application.Services.DTOs;
using MedCare.Application.Services.Interfaces;
using MedCare.Domain.Services;

namespace MedCare.Application.Services;

public class BranchServiceCatalog : IBranchServiceCatalog
{
    private readonly IBranchServiceRepository _branchServiceRepository;
    private readonly IBranchRepository _branchRepository;
    private readonly IClinicServiceRepository _clinicServiceRepository;
    private readonly IUnitOfWork _unitOfWork;

    public BranchServiceCatalog(IBranchServiceRepository branchServiceRepository,IBranchRepository branchRepository,IClinicServiceRepository clinicServiceRepository,IUnitOfWork unitOfWork)
    {
        _branchServiceRepository = branchServiceRepository;
        _branchRepository = branchRepository;
        _clinicServiceRepository = clinicServiceRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<BranchServiceListDto?> GetByIdAsync(Guid id,CancellationToken cancellationToken = default)
    {
        var branchService = await _branchServiceRepository.GetByIdAsync(id, cancellationToken);

        return branchService is null ? null : MapToDto(branchService);
    }

    public async Task<IReadOnlyList<BranchServiceListDto>> GetByBranchAsync(Guid branchId,CancellationToken cancellationToken = default)
    {
        var branchServices = await _branchServiceRepository.GetByBranchAsync(branchId, cancellationToken);

        return branchServices.Select(MapToDto).ToList();
    }

    public async Task<BranchServiceListDto> CreateAsync(CreateBranchServiceDto dto,CancellationToken cancellationToken = default)
    {
        if (dto.BranchId == Guid.Empty)
            throw new ArgumentException("Branch is required.");

        if (dto.ClinicServiceId == Guid.Empty)
            throw new ArgumentException("Clinic service is required.");

        if (dto.Price < 0)
            throw new ArgumentException("Price cannot be negative.");

        if (dto.DurationMinutes is < 1 or > 1440)
            throw new ArgumentException("Duration must be between 1 and 1440 minutes.");

        var branch = await _branchRepository.GetByIdAsync(dto.BranchId, cancellationToken);

        if (branch is null || !branch.IsActive)
            throw new InvalidOperationException("Branch does not exist or is inactive.");

        var clinicService = await _clinicServiceRepository.GetByIdAsync(dto.ClinicServiceId, cancellationToken);

        if (clinicService is null || !clinicService.IsActive)
            throw new InvalidOperationException("Clinic service does not exist or is inactive.");

        var existingServices = await _branchServiceRepository.GetByBranchAsync(dto.BranchId, cancellationToken);

        if (existingServices.Any(x => x.ClinicServiceId == dto.ClinicServiceId))
            throw new InvalidOperationException("This service is already assigned to the branch.");

        var branchService = new BranchService
        {
            BranchId = dto.BranchId,
            ClinicServiceId = dto.ClinicServiceId,
            Price = dto.Price,
            DurationMinutes = dto.DurationMinutes
        };

        await _branchServiceRepository.AddAsync(branchService, cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var created = await _branchServiceRepository.GetByIdAsync(branchService.Id, cancellationToken);

        return MapToDto(created!);
    }

    private static BranchServiceListDto MapToDto(BranchService entity)
    {
        return new BranchServiceListDto
        {
            Id = entity.Id,
            BranchId = entity.BranchId,
            BranchName = entity.Branch.Name,
            ClinicServiceId = entity.ClinicServiceId,
            ServiceName = entity.ClinicService.Name,
            Price = entity.Price,
            DurationMinutes = entity.DurationMinutes,
            IsActive = entity.IsActive
        };
    }
}