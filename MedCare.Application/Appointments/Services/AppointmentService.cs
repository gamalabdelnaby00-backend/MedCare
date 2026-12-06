using MedCare.Application.Appointments.DTOs;
using MedCare.Application.Appointments.Interfaces;
using MedCare.Application.Common.Interfaces;
using MedCare.Application.Clinics.Interfaces;
using MedCare.Application.Doctors.Interfaces;
using MedCare.Application.Patients.Interfaces;
using MedCare.Application.Schedules.Interfaces;
using MedCare.Application.Services.Interfaces;
using MedCare.Application.Notifications.Interfaces;
using MedCare.Application.Queues.Interfaces;
using MedCare.Domain.Appointments;
using MedCare.Domain.Queues;
using MedCare.Domain.Schedules;
using System.Data;

namespace MedCare.Application.Appointments.Services;

public class AppointmentService : IAppointmentService
{
    private readonly IAppointmentRepository _appointmentRepository;
    private readonly IPatientRepository _patientRepository;
    private readonly IBranchRepository _branchRepository;
    private readonly IDoctorRepository _doctorRepository;
    private readonly IBranchServiceRepository _branchServiceRepository;
    private readonly IScheduleRepository _scheduleRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly INotificationService? _notificationService;
    private readonly IQueueRepository? _queueRepository;
    private readonly ICurrentUserService? _currentUser;

    public AppointmentService(
        IAppointmentRepository appointmentRepository,
        IPatientRepository patientRepository,
        IBranchRepository branchRepository,
        IDoctorRepository doctorRepository,
        IBranchServiceRepository branchServiceRepository,
        IScheduleRepository scheduleRepository,
        IUnitOfWork unitOfWork,
        INotificationService? notificationService = null,
        IQueueRepository? queueRepository = null,
        ICurrentUserService? currentUser = null)
    {
        _appointmentRepository = appointmentRepository;
        _patientRepository = patientRepository;
        _branchRepository = branchRepository;
        _doctorRepository = doctorRepository;
        _branchServiceRepository = branchServiceRepository;
        _scheduleRepository = scheduleRepository;
        _unitOfWork = unitOfWork;
        _notificationService = notificationService;
        _queueRepository = queueRepository;
        _currentUser = currentUser;
    }

    public async Task<AppointmentResponseDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var appointment = await _appointmentRepository.GetByIdAsync(id, cancellationToken);

        if (appointment is null)
            return null;

        return MapToResponse(appointment);
    }

    public async Task<IReadOnlyList<AppointmentResponseDto>> GetByDateAsync(Guid branchId, DateTime date, CancellationToken cancellationToken = default)
    {
        var appointments = await _appointmentRepository.GetByDateAsync(branchId, date, cancellationToken);

        return appointments.Select(MapToResponse).ToList();
    }

    public async Task<IReadOnlyList<AppointmentResponseDto>> GetByPatientAsync(Guid patientId, CancellationToken cancellationToken = default)
    {
        var appointments = await _appointmentRepository.GetByPatientAsync(patientId, cancellationToken);

        return appointments.Select(MapToResponse).ToList();
    }

    public async Task<AppointmentResponseDto> CreateAsync(CreateAppointmentDto dto, CancellationToken cancellationToken = default)
    {
        if (dto.PatientId == Guid.Empty || dto.BranchId == Guid.Empty || dto.DoctorId == Guid.Empty || dto.BranchServiceId == Guid.Empty)
        {
            throw new InvalidOperationException("Patient, branch, doctor and service are required.");
        }

        if (dto.StartAt == default)
        {
            throw new InvalidOperationException("Appointment start time is required.");
        }

        // DateTime values received from JSON may be UTC or Unspecified. Compare them
        // consistently with the server's local clinic time to reject past bookings.
        var requestedStartLocal = dto.StartAt.Kind == DateTimeKind.Utc
            ? dto.StartAt.ToLocalTime()
            : dto.StartAt;
        if (requestedStartLocal <= DateTime.Now)
        {
            throw new InvalidOperationException("Appointment start time must be in the future.");
        }

        if (!Enum.IsDefined(dto.Source))
        {
            throw new InvalidOperationException("Invalid appointment source.");
        }

        if (dto.VisitReason?.Length > 1000)
            throw new InvalidOperationException("Visit reason cannot exceed 1000 characters.");

        var patient = await _patientRepository.GetByIdAsync(dto.PatientId, cancellationToken);

        if (patient is null || !patient.IsActive)
            throw new InvalidOperationException("Patient was not found or is inactive.");

        var branch = await _branchRepository.GetByIdAsync(dto.BranchId, cancellationToken);

        if (branch is null || !branch.IsActive)
            throw new InvalidOperationException("Branch was not found or is inactive.");

        var doctors = await _doctorRepository.GetByBranchAsync(dto.BranchId, cancellationToken);

        var doctor = doctors.FirstOrDefault(x => x.Id == dto.DoctorId && x.IsActive);

        if (doctor is null)
            throw new InvalidOperationException("Doctor is not active in the selected branch.");

        if (doctor.Specialty is null ||
            !doctor.Specialty.Specialty.IsActive ||
            !branch.Specialties.Any(x =>
                x.IsActive &&
                x.SpecialtyId == doctor.Specialty.SpecialtyId &&
                x.Specialty.IsActive))
        {
            throw new InvalidOperationException("Doctor specialty is not active in the selected branch.");
        }

        var branchService = await _branchServiceRepository.GetByIdAsync(dto.BranchServiceId, cancellationToken);

        if (branchService is null || !branchService.IsActive || !branchService.ClinicService.IsActive || branchService.BranchId != dto.BranchId)
        {
            throw new InvalidOperationException("The selected service is unavailable in this branch.");
        }

        if (branchService.DurationMinutes <= 0 || branchService.Price < 0)
        {
            throw new InvalidOperationException("The service duration or price is invalid.");
        }
        var endAt = await ValidateSlotAsync(dto.DoctorId, dto.BranchId, dto.StartAt, branchService.DurationMinutes, cancellationToken);


        return await _unitOfWork.ExecuteInTransactionAsync(async transactionToken =>
            {
                await _appointmentRepository.AcquireBookingLocksAsync(dto.DoctorId,dto.PatientId,transactionToken);

                var hasDoctorConflict = await _appointmentRepository.HasDoctorConflictAsync(dto.DoctorId,dto.StartAt,endAt,transactionToken);

                if (hasDoctorConflict)
                    throw new InvalidOperationException("Doctor already has an appointment during this time.");

                var hasPatientConflict = await _appointmentRepository.HasPatientConflictAsync(dto.PatientId,dto.StartAt,endAt,transactionToken);

                if (hasPatientConflict)
                    throw new InvalidOperationException("Patient already has an appointment during this time.");

                var appointment = new Appointment
                {
                    PatientId = dto.PatientId,
                    BranchId = dto.BranchId,
                    DoctorId = dto.DoctorId,
                    BranchServiceId = dto.BranchServiceId,
                    StartAt = dto.StartAt,
                    EndAt = endAt,
                    ServicePrice = branchService.Price,
                    Source = dto.Source,
                    Status = AppointmentStatus.Pending,
                    VisitReason = dto.VisitReason?.Trim(),
                    Notes = dto.Notes?.Trim()
                };

                appointment.StatusHistory.Add(BuildHistory(appointment, null, AppointmentStatus.Pending, "Created", null));

                await _appointmentRepository.AddAsync(appointment, transactionToken);
                await _patientRepository.AddToBranchAsync(dto.PatientId, dto.BranchId, transactionToken);

                await _unitOfWork.SaveChangesAsync(transactionToken);

                await NotifyAppointmentAsync(
                    "NewAppointment",
                    "حجز جديد",
                    $"تم تسجيل حجز جديد للمريض {patient.FullName} مع د. {doctor.FullName} بفرع {branch.Name} بتاريخ {dto.StartAt:dd/MM/yyyy HH:mm}، والحجز في انتظار التأكيد.",
                    transactionToken);

                return MapToResponse(appointment);
            },
            IsolationLevel.ReadCommitted,cancellationToken);


    }

    /// <summary>
    /// Validates that a slot fits the doctor's schedule (working day, holidays, hours, slot grid, breaks).
    /// Returns the appointment end time. Conflict checks against other appointments are done by the caller.
    /// </summary>
    private async Task<DateTime> ValidateSlotAsync(Guid doctorId, Guid branchId, DateTime startAt, int durationMinutes, CancellationToken cancellationToken)
    {
        var endAt = startAt.AddMinutes(durationMinutes);

        if (DateOnly.FromDateTime(endAt) != DateOnly.FromDateTime(startAt))
        {
            throw new InvalidOperationException("Appointment cannot extend beyond the selected day.");
        }

        var appointmentDate = DateOnly.FromDateTime(startAt);
        var appointmentStart = TimeOnly.FromDateTime(startAt);
        var appointmentEnd = TimeOnly.FromDateTime(endAt);

        var schedules = await _scheduleRepository.GetByDoctorAndBranchAsync(doctorId, branchId, cancellationToken);

        var schedule = schedules.FirstOrDefault(x => x.IsActive && x.DayOfWeek == startAt.DayOfWeek);

        if (schedule is null)
            throw new InvalidOperationException("Doctor does not work on the selected day.");

        var exceptions = await _scheduleRepository.GetExceptionsAsync(doctorId, branchId, appointmentDate, appointmentDate, cancellationToken);

        var exception = exceptions.FirstOrDefault(x => x.IsActive);

        if (exception?.Type == ScheduleExceptionType.Holiday)
            throw new InvalidOperationException("Doctor is unavailable on the selected date.");


        var workingStart = schedule.StartTime;
        var workingEnd = schedule.EndTime;
        var slotDurationMinutes = schedule.SlotDurationMinutes;

        if (exception?.Type == ScheduleExceptionType.ModifiedWorkingHours)
        {
            if (exception.StartTime.HasValue)
                workingStart = exception.StartTime.Value;

            if (exception.EndTime.HasValue)
                workingEnd = exception.EndTime.Value;

            if (exception.SlotDurationMinutes.HasValue)
                slotDurationMinutes = exception.SlotDurationMinutes.Value;
        }

        if (slotDurationMinutes <= 0)
            throw new InvalidOperationException("Invalid appointment slot duration.");

        if (workingStart >= workingEnd)
            throw new InvalidOperationException("Doctor working hours are invalid.");

        if (appointmentStart < workingStart || appointmentEnd > workingEnd)
        {
            throw new InvalidOperationException("Appointment is outside the doctor's working hours.");
        }

        var slotOffset = appointmentStart.ToTimeSpan() - workingStart.ToTimeSpan();

        if (slotOffset.Ticks % TimeSpan.FromMinutes(slotDurationMinutes).Ticks != 0)
        {
            throw new InvalidOperationException("Appointment start time does not match the schedule slot intervals.");
        }

        var hasBreakConflict = schedule.Breaks.Any(x => appointmentStart < x.EndTime && appointmentEnd > x.StartTime);

        if (hasBreakConflict)
            throw new InvalidOperationException("Appointment overlaps with a break.");

        return endAt;
    }

    private static AppointmentResponseDto MapToResponse(Appointment appointment)
    {
        return new AppointmentResponseDto
        {
            Id = appointment.Id,
            PatientId = appointment.PatientId,
            BranchId = appointment.BranchId,
            DoctorId = appointment.DoctorId,
            BranchServiceId = appointment.BranchServiceId,
            StartAt = appointment.StartAt,
            EndAt = appointment.EndAt,
            Status = appointment.Status,
            ReferenceNumber = appointment.ReferenceNumber is null ? null : $"MC-{appointment.ReferenceNumber}",
            Source = appointment.Source,
            VisitReason = appointment.VisitReason,
            Notes = appointment.Notes,
            ConfirmedAt = appointment.ConfirmedAt,
            CheckedInAt = appointment.CheckedInAt,
            CompletedAt = appointment.CompletedAt,
            CancelledAt = appointment.CancelledAt,
            CancellationReason = appointment.CancellationReason,
            ServicePrice = appointment.ServicePrice,
            CreatedAt = appointment.CreatedAt,
            UpdatedAt = appointment.UpdatedAt,
            IsActive = appointment.IsActive
        };
    }
    public async Task<AppointmentResponseDto> ConfirmAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var appointment = await _appointmentRepository.GetByIdAsync(id, cancellationToken);

        if (appointment is null)
            throw new KeyNotFoundException("Appointment was not found.");

        if (!appointment.IsActive)
            throw new InvalidOperationException("Appointment is inactive.");

        if (appointment.Status != AppointmentStatus.Pending)
            throw new InvalidOperationException("Only pending appointments can be confirmed.");

        appointment.Status = AppointmentStatus.Confirmed;
        appointment.ConfirmedAt = DateTime.UtcNow;
        appointment.UpdatedAt = DateTime.UtcNow;
        await RecordHistoryAsync(appointment, AppointmentStatus.Pending, AppointmentStatus.Confirmed, "Confirmed", null, cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        await NotifyAppointmentAsync("AppointmentConfirmed", "تم تأكيد الحجز", BuildAppointmentMessage(appointment, "تم تأكيد الحجز"), cancellationToken);

        return MapToResponse(appointment);
    }
    public async Task<AppointmentResponseDto> CheckInAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var appointment = await _appointmentRepository.GetByIdAsync(id, cancellationToken);

        if (appointment is null)
            throw new KeyNotFoundException("Appointment was not found.");

        if (!appointment.IsActive)
            throw new InvalidOperationException("Appointment is inactive.");

        if (appointment.Status != AppointmentStatus.Confirmed)
            throw new InvalidOperationException("Only confirmed appointments can be checked in.");

        appointment.Status = AppointmentStatus.CheckedIn;
        appointment.CheckedInAt = DateTime.UtcNow;
        appointment.UpdatedAt = DateTime.UtcNow;
        await RecordHistoryAsync(appointment, AppointmentStatus.Confirmed, AppointmentStatus.CheckedIn, "CheckedIn", null, cancellationToken);

        // Issue a queue ticket in the same save as the check-in, so both succeed or fail together.
        if (_queueRepository is not null && await _queueRepository.GetByAppointmentIdAsync(appointment.Id, cancellationToken) is null)
        {
            var queueDate = DateOnly.FromDateTime(appointment.StartAt);
            await _queueRepository.AddAsync(new QueueTicket
            {
                BranchId = appointment.BranchId,
                AppointmentId = appointment.Id,
                QueueDate = queueDate,
                QueueNumber = await _queueRepository.GetNextQueueNumberAsync(appointment.BranchId, queueDate, cancellationToken),
                IssuedAt = DateTime.UtcNow
            }, cancellationToken);
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        await NotifyAppointmentAsync("AppointmentCheckedIn", "تم تسجيل حضور المريض", BuildAppointmentMessage(appointment, "تم تسجيل حضور المريض"), cancellationToken);

        return MapToResponse(appointment);
    }
    public async Task<AppointmentResponseDto> CompleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var appointment = await _appointmentRepository.GetByIdAsync(id, cancellationToken);

        if (appointment is null)
            throw new KeyNotFoundException("Appointment was not found.");

        if (!appointment.IsActive)
            throw new InvalidOperationException("Appointment is inactive.");

        if (appointment.Status is not (AppointmentStatus.CheckedIn or AppointmentStatus.InProgress))
            throw new InvalidOperationException("Only checked-in or in-progress appointments can be completed.");

        var previousStatus = appointment.Status;
        appointment.Status = AppointmentStatus.Completed;
        appointment.CompletedAt = DateTime.UtcNow;
        appointment.UpdatedAt = DateTime.UtcNow;
        await RecordHistoryAsync(appointment, previousStatus, AppointmentStatus.Completed, "Completed", null, cancellationToken);

        if (_queueRepository is not null)
        {
            var ticket = await _queueRepository.GetByAppointmentIdAsync(appointment.Id, cancellationToken);
            if (ticket is not null && ticket.Status is not (QueueStatus.Completed or QueueStatus.Cancelled))
            {
                var now = DateTime.UtcNow;
                ticket.Status = QueueStatus.Completed;
                ticket.CalledAt ??= now;
                ticket.StartedAt ??= now;
                ticket.CompletedAt = now;
                ticket.UpdatedAt = now;
            }
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        await NotifyAppointmentAsync("AppointmentCompleted", "اكتملت الزيارة", BuildAppointmentMessage(appointment, "اكتملت الزيارة"), cancellationToken);

        return MapToResponse(appointment);
    }
    public async Task<AppointmentResponseDto> CancelAsync(Guid id, CancelAppointmentDto dto, CancellationToken cancellationToken = default)
    {
        var appointment = await _appointmentRepository.GetByIdAsync(id, cancellationToken);

        if (appointment is null)
            throw new KeyNotFoundException("Appointment was not found.");

        if (!appointment.IsActive)
            throw new InvalidOperationException("Appointment is inactive.");

        if (appointment.Status != AppointmentStatus.Pending && appointment.Status != AppointmentStatus.Confirmed)
            throw new InvalidOperationException("Only pending or confirmed appointments can be cancelled.");

        var previousStatus = appointment.Status;
        appointment.Status = AppointmentStatus.Cancelled;
        appointment.CancelledAt = DateTime.UtcNow;
        appointment.CancellationReason = string.IsNullOrWhiteSpace(dto.CancellationReason) ? null : dto.CancellationReason.Trim();
        appointment.UpdatedAt = DateTime.UtcNow;
        await RecordHistoryAsync(appointment, previousStatus, AppointmentStatus.Cancelled, "Cancelled", appointment.CancellationReason, cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        await NotifyAppointmentAsync("AppointmentCancelled", "تم إلغاء الحجز", BuildAppointmentMessage(appointment, "تم إلغاء الحجز"), cancellationToken);

        return MapToResponse(appointment);
    }
    public Task<AppointmentResponseDto> RejectAsync(Guid id, CancellationToken cancellationToken = default)
        => RejectCoreAsync(id, null, cancellationToken);

    public Task<AppointmentResponseDto> RejectWithReasonAsync(Guid id, RejectAppointmentDto dto, CancellationToken cancellationToken = default)
    {
        var reason = dto?.Reason?.Trim();
        if (string.IsNullOrEmpty(reason))
            throw new InvalidOperationException("A rejection reason is required.");
        if (reason.Length > 1000)
            throw new InvalidOperationException("Rejection reason cannot exceed 1000 characters.");

        return RejectCoreAsync(id, reason, cancellationToken);
    }

    private async Task<AppointmentResponseDto> RejectCoreAsync(Guid id, string? reason, CancellationToken cancellationToken)
    {
        var appointment = await _appointmentRepository.GetByIdAsync(id, cancellationToken);

        if (appointment is null)
            throw new KeyNotFoundException("Appointment was not found.");

        if (!appointment.IsActive)
            throw new InvalidOperationException("Appointment is inactive.");

        if (appointment.Status != AppointmentStatus.Pending)
            throw new InvalidOperationException("Only pending appointments can be rejected.");

        appointment.Status = AppointmentStatus.Rejected;
        // The rejection reason is kept in CancellationReason so existing screens that list it keep working;
        // the audit trail (status history) records it as well.
        appointment.CancellationReason = reason;
        appointment.UpdatedAt = DateTime.UtcNow;
        await RecordHistoryAsync(appointment, AppointmentStatus.Pending, AppointmentStatus.Rejected, "Rejected", reason, cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        await NotifyAppointmentAsync("AppointmentRejected", "تم رفض الحجز", BuildAppointmentMessage(appointment, "تم رفض الحجز"), cancellationToken);

        return MapToResponse(appointment);
    }

    public async Task<AppointmentResponseDto> MarkNoShowAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var appointment = await _appointmentRepository.GetByIdAsync(id, cancellationToken);

        if (appointment is null)
            throw new KeyNotFoundException("Appointment was not found.");

        if (!appointment.IsActive)
            throw new InvalidOperationException("Appointment is inactive.");

        if (appointment.Status != AppointmentStatus.Confirmed)
            throw new InvalidOperationException("Only confirmed appointments can be marked as no-show.");

        if (appointment.EndAt > DateTime.UtcNow)
            throw new InvalidOperationException("An appointment cannot be marked as no-show before its scheduled end time.");
        appointment.Status = AppointmentStatus.NoShow;
        appointment.UpdatedAt = DateTime.UtcNow;
        await RecordHistoryAsync(appointment, AppointmentStatus.Confirmed, AppointmentStatus.NoShow, "NoShow", null, cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        await NotifyAppointmentAsync("AppointmentNoShow", "لم يحضر المريض", BuildAppointmentMessage(appointment, "تم تسجيل عدم حضور المريض"), cancellationToken);

        return MapToResponse(appointment);
    }

    public async Task<AppointmentResponseDto> StartAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var appointment = await _appointmentRepository.GetByIdAsync(id, cancellationToken);

        if (appointment is null)
            throw new KeyNotFoundException("Appointment was not found.");

        if (!appointment.IsActive)
            throw new InvalidOperationException("Appointment is inactive.");

        if (appointment.Status != AppointmentStatus.CheckedIn)
            throw new InvalidOperationException("Only checked-in appointments can be started.");

        appointment.Status = AppointmentStatus.InProgress;
        appointment.UpdatedAt = DateTime.UtcNow;
        await RecordHistoryAsync(appointment, AppointmentStatus.CheckedIn, AppointmentStatus.InProgress, "ConsultationStarted", null, cancellationToken);

        // Keep the queue ticket in step with the appointment, in the same save.
        if (_queueRepository is not null)
        {
            var ticket = await _queueRepository.GetByAppointmentIdAsync(appointment.Id, cancellationToken);
            if (ticket is not null && ticket.Status is QueueStatus.Waiting or QueueStatus.Called)
            {
                var now = DateTime.UtcNow;
                ticket.Status = QueueStatus.InProgress;
                ticket.CalledAt ??= now;
                ticket.StartedAt = now;
                ticket.UpdatedAt = now;
            }
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return MapToResponse(appointment);
    }

    public async Task<AppointmentResponseDto> RescheduleAsync(Guid id, RescheduleAppointmentDto dto, CancellationToken cancellationToken = default)
    {
        if (dto is null || dto.NewStartAt == default)
            throw new InvalidOperationException("The new appointment start time is required.");

        var reason = dto.Reason?.Trim();
        if (string.IsNullOrEmpty(reason))
            throw new InvalidOperationException("A reschedule reason is required.");
        if (reason.Length > 1000)
            throw new InvalidOperationException("Reschedule reason cannot exceed 1000 characters.");

        var requestedStartLocal = dto.NewStartAt.Kind == DateTimeKind.Utc
            ? dto.NewStartAt.ToLocalTime()
            : dto.NewStartAt;
        if (requestedStartLocal <= DateTime.Now)
            throw new InvalidOperationException("Appointment start time must be in the future.");

        var appointment = await _appointmentRepository.GetByIdAsync(id, cancellationToken);

        if (appointment is null)
            throw new KeyNotFoundException("Appointment was not found.");

        if (!appointment.IsActive)
            throw new InvalidOperationException("Appointment is inactive.");

        if (appointment.Status is not (AppointmentStatus.Pending or AppointmentStatus.Confirmed))
            throw new InvalidOperationException("Only pending or confirmed appointments can be rescheduled.");

        if (dto.NewStartAt == appointment.StartAt)
            throw new InvalidOperationException("The new start time is the same as the current start time.");

        var durationMinutes = (int)(appointment.EndAt - appointment.StartAt).TotalMinutes;
        if (durationMinutes <= 0)
            throw new InvalidOperationException("The appointment duration is invalid.");

        var newEndAt = await ValidateSlotAsync(appointment.DoctorId, appointment.BranchId, dto.NewStartAt, durationMinutes, cancellationToken);

        return await _unitOfWork.ExecuteInTransactionAsync(async transactionToken =>
            {
                await _appointmentRepository.AcquireBookingLocksAsync(appointment.DoctorId, appointment.PatientId, transactionToken);

                if (await _appointmentRepository.HasDoctorConflictExcludingAsync(appointment.DoctorId, dto.NewStartAt, newEndAt, appointment.Id, transactionToken))
                    throw new InvalidOperationException("Doctor already has an appointment during this time.");

                if (await _appointmentRepository.HasPatientConflictExcludingAsync(appointment.PatientId, dto.NewStartAt, newEndAt, appointment.Id, transactionToken))
                    throw new InvalidOperationException("Patient already has an appointment during this time.");

                var previousStartAt = appointment.StartAt;
                appointment.StartAt = dto.NewStartAt;
                appointment.EndAt = newEndAt;
                appointment.UpdatedAt = DateTime.UtcNow;
                await RecordHistoryAsync(appointment, appointment.Status, appointment.Status, "Rescheduled", reason, transactionToken, previousStartAt, dto.NewStartAt);

                await _unitOfWork.SaveChangesAsync(transactionToken);

                await NotifyAppointmentAsync(
                    "AppointmentRescheduled",
                    "تم تغيير موعد الحجز",
                    $"{BuildAppointmentMessage(appointment, "تم تغيير موعد الحجز")} الموعد السابق: {previousStartAt:dd/MM/yyyy HH:mm}.",
                    transactionToken);

                return MapToResponse(appointment);
            },
            IsolationLevel.ReadCommitted, cancellationToken);
    }

    public async Task<IReadOnlyList<AppointmentStatusHistoryDto>> GetHistoryAsync(Guid id, CancellationToken cancellationToken = default)
    {
        // Loading through the scoped repository first guarantees the caller may see this appointment.
        var appointment = await _appointmentRepository.GetByIdAsync(id, cancellationToken);
        if (appointment is null)
            throw new KeyNotFoundException("Appointment was not found.");

        var history = await _appointmentRepository.GetStatusHistoryAsync(id, cancellationToken);
        return history.Select(x => new AppointmentStatusHistoryDto
        {
            Id = x.Id,
            Action = x.Action,
            FromStatus = x.FromStatus,
            ToStatus = x.ToStatus,
            PreviousStartAt = x.PreviousStartAt,
            NewStartAt = x.NewStartAt,
            Reason = x.Reason,
            ChangedByUserId = x.ChangedByUserId,
            ChangedByName = x.ChangedByName,
            ChangedAt = x.ChangedAt
        }).ToList();
    }

    private AppointmentStatusHistory BuildHistory(
        Appointment appointment,
        AppointmentStatus? from,
        AppointmentStatus to,
        string action,
        string? reason,
        DateTime? previousStartAt = null,
        DateTime? newStartAt = null)
    {
        return new AppointmentStatusHistory
        {
            AppointmentId = appointment.Id,
            Action = action,
            FromStatus = from,
            ToStatus = to,
            PreviousStartAt = previousStartAt,
            NewStartAt = newStartAt,
            Reason = reason,
            ChangedByUserId = _currentUser?.UserId,
            ChangedByName = _currentUser?.UserName,
            ChangedAt = DateTime.UtcNow
        };
    }

    /// <summary>Writes a history row for an already-tracked appointment (explicit Add, see AddStatusHistoryAsync).</summary>
    private Task RecordHistoryAsync(
        Appointment appointment,
        AppointmentStatus? from,
        AppointmentStatus to,
        string action,
        string? reason,
        CancellationToken cancellationToken,
        DateTime? previousStartAt = null,
        DateTime? newStartAt = null)
    {
        return _appointmentRepository.AddStatusHistoryAsync(
            BuildHistory(appointment, from, to, action, reason, previousStartAt, newStartAt),
            cancellationToken);
    }

    private async Task NotifyAppointmentAsync(string type, string title, string message, CancellationToken cancellationToken)
    {
        if (_notificationService is null)
            return;

        // Role names are intentionally resolved by the notification repository; absent roles are ignored.
        await _notificationService.SendToRoleAsync("Admin", title, message, type, cancellationToken);
        await _notificationService.SendToRoleAsync("Reception", title, message, type, cancellationToken);
    }

    private static string BuildAppointmentMessage(Appointment appointment, string action)
    {
        var patientName = appointment.Patient?.FullName ?? "مريض";
        var doctorName = appointment.Doctor?.FullName ?? "الطبيب";
        var branchName = appointment.Branch?.Name ?? "الفرع";
        return $"{action}: المريض {patientName}، د. {doctorName}، فرع {branchName}، {appointment.StartAt:dd/MM/yyyy HH:mm}.";
    }
}
