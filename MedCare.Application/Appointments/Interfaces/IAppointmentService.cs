using MedCare.Application.Appointments.DTOs;

namespace MedCare.Application.Appointments.Interfaces;
public interface IAppointmentService
{
    Task<AppointmentResponseDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<AppointmentResponseDto>> GetByDateAsync(Guid branchId, DateTime date, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<AppointmentResponseDto>> GetByPatientAsync(Guid patientId, CancellationToken cancellationToken = default);
    Task<AppointmentResponseDto> CreateAsync(CreateAppointmentDto dto, CancellationToken cancellationToken = default);
    Task<AppointmentResponseDto> ConfirmAsync(Guid id, CancellationToken cancellationToken = default);
    Task<AppointmentResponseDto> CheckInAsync(Guid id, CancellationToken cancellationToken = default);
    Task<AppointmentResponseDto> CompleteAsync(Guid id, CancellationToken cancellationToken = default);
    Task<AppointmentResponseDto> CancelAsync(Guid id, CancelAppointmentDto dto, CancellationToken cancellationToken = default);
    Task<AppointmentResponseDto> RejectAsync(Guid id, CancellationToken cancellationToken = default);
    Task<AppointmentResponseDto> MarkNoShowAsync(Guid id, CancellationToken cancellationToken = default);
    Task<AppointmentResponseDto> RejectWithReasonAsync(Guid id, RejectAppointmentDto dto, CancellationToken cancellationToken = default);
    Task<AppointmentResponseDto> RescheduleAsync(Guid id, RescheduleAppointmentDto dto, CancellationToken cancellationToken = default);
    Task<AppointmentResponseDto> StartAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<AppointmentStatusHistoryDto>> GetHistoryAsync(Guid id, CancellationToken cancellationToken = default);
}