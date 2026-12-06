using MedCare.Application.PublicPortal.DTOs;

namespace MedCare.Application.PublicPortal.Interfaces;

public interface IPublicPortalService
{
    Task<PublicClinicProfileDto?> GetClinicProfileAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<PublicTimeSlotDto>> GetAvailableSlotsAsync(Guid branchId, Guid doctorId, Guid branchServiceId, DateOnly date, CancellationToken cancellationToken = default);
    Task<PublicBookingResponseDto> CreateBookingAsync(PublicBookingRequestDto request, CancellationToken cancellationToken = default);
}
