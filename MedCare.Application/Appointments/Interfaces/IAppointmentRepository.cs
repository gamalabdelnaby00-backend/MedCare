using MedCare.Domain.Appointments;

namespace MedCare.Application.Appointments.Interfaces;

public interface IAppointmentRepository
{
    Task<Appointment?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Appointment>> GetByDateAsync(Guid branchId, DateTime date, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Appointment>> GetByPatientAsync(Guid patientId, CancellationToken cancellationToken = default);
    Task<bool> HasDoctorConflictAsync(Guid doctorId, DateTime startAt, DateTime endAt, CancellationToken cancellationToken = default);
    Task<bool> HasPatientConflictAsync(Guid patientId, DateTime startAt, DateTime endAt, CancellationToken cancellationToken = default);
    Task<bool> HasBlockingAppointmentsOnDateAsync(Guid doctorId, Guid branchId, DateOnly date, CancellationToken cancellationToken = default);
    Task<bool> HasBlockingAppointmentsOutsideWorkingHoursAsync(Guid doctorId, Guid branchId, DateOnly date, TimeOnly startTime, TimeOnly endTime, CancellationToken cancellationToken = default);
    Task<bool> HasDoctorConflictExcludingAsync(Guid doctorId, DateTime startAt, DateTime endAt, Guid excludedAppointmentId, CancellationToken cancellationToken = default);
    Task<bool> HasPatientConflictExcludingAsync(Guid patientId, DateTime startAt, DateTime endAt, Guid excludedAppointmentId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<AppointmentStatusHistory>> GetStatusHistoryAsync(Guid appointmentId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Appointment>> GetByDoctorAsync(Guid doctorId, DateTime fromInclusive, DateTime toExclusive, Guid? branchId, CancellationToken cancellationToken = default);
    Task AddStatusHistoryAsync(AppointmentStatusHistory entry, CancellationToken cancellationToken = default);
    Task AddAsync(Appointment appointment, CancellationToken cancellationToken = default);
    Task AcquireBookingLocksAsync(Guid doctorId, Guid patientId, CancellationToken cancellationToken = default);
}
