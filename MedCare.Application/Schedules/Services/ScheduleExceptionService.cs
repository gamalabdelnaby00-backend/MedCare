using MedCare.Application.Common.Interfaces;
using MedCare.Application.Doctors.Interfaces;
using MedCare.Application.Clinics.Interfaces;
using MedCare.Application.Appointments.Interfaces;
using MedCare.Application.Schedules.DTOs;
using MedCare.Application.Schedules.Interfaces;
using MedCare.Domain.Schedules;

namespace MedCare.Application.Schedules.Services;

public class ScheduleExceptionService : IScheduleExceptionService
{
    private readonly IScheduleRepository _scheduleRepository;
    private readonly IDoctorRepository _doctorRepository;
    private readonly IBranchRepository _branchRepository;
    private readonly IAppointmentRepository _appointmentRepository;
    private readonly IUnitOfWork _unitOfWork;

    public ScheduleExceptionService(
        IScheduleRepository scheduleRepository,
        IDoctorRepository doctorRepository,
        IBranchRepository branchRepository,
        IAppointmentRepository appointmentRepository,
        IUnitOfWork unitOfWork)
    {
        _scheduleRepository = scheduleRepository;
        _doctorRepository = doctorRepository;
        _branchRepository = branchRepository;
        _appointmentRepository = appointmentRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<IReadOnlyList<ScheduleExceptionListDto>>
        GetByDoctorAndBranchAsync(
            Guid doctorId,
            Guid branchId,
            DateOnly fromDate,
            DateOnly toDate,
            CancellationToken cancellationToken = default)
    {
        if (doctorId == Guid.Empty || branchId == Guid.Empty)
            throw new ArgumentException("Doctor and branch are required.");

        if (fromDate > toDate)
            throw new ArgumentException("From date must be before or equal to to date.");

        var exceptions = await _scheduleRepository.GetExceptionsAsync(
            doctorId,
            branchId,
            fromDate,
            toDate,
            cancellationToken);

        return exceptions.Select(MapToDto).ToList();
    }

    public async Task<ScheduleExceptionListDto> CreateAsync(
        CreateScheduleExceptionDto dto,
        CancellationToken cancellationToken = default)
    {
        if (dto.DoctorId == Guid.Empty || dto.BranchId == Guid.Empty)
            throw new ArgumentException("Doctor and branch are required.");

        if (dto.ExceptionDate == default)
            throw new ArgumentException("Exception date is required.");

        if (!Enum.IsDefined(dto.Type))
            throw new ArgumentException("Invalid exception type.");

        if (dto.Type == ScheduleExceptionType.Holiday)
        {
            if (dto.StartTime.HasValue ||
                dto.EndTime.HasValue ||
                dto.SlotDurationMinutes.HasValue)
            {
                throw new ArgumentException("Holiday exception cannot contain working hours or slot duration.");
            }
        }

        if (dto.Type == ScheduleExceptionType.ModifiedWorkingHours)
        {
            if (!dto.StartTime.HasValue || !dto.EndTime.HasValue)
                throw new ArgumentException("Modified working hours require start time and end time.");

            if (dto.StartTime.Value >= dto.EndTime.Value)
                throw new ArgumentException("Start time must be before end time.");

            if (dto.SlotDurationMinutes.HasValue &&
                dto.SlotDurationMinutes.Value < 1)
            {
                throw new ArgumentException("Slot duration must be greater than zero.");
            }
        }

        var doctor = await _doctorRepository.GetByIdAsync(
            dto.DoctorId,
            cancellationToken);

        if (doctor is null || !doctor.IsActive)
            throw new KeyNotFoundException("Active doctor was not found.");

        var branch = await _branchRepository.GetByIdAsync(
            dto.BranchId,
            cancellationToken);

        if (branch is null || !branch.IsActive)
            throw new KeyNotFoundException("Active branch was not found.");

        if (!doctor.Branches.Any(x => x.BranchId == dto.BranchId))
            throw new InvalidOperationException("Doctor is not assigned to this branch.");

        var schedules = await _scheduleRepository.GetByDoctorAndBranchAsync(
            dto.DoctorId,
            dto.BranchId,
            cancellationToken);

        var schedule = schedules.FirstOrDefault(x =>
            x.IsActive &&
            x.DayOfWeek == dto.ExceptionDate.DayOfWeek);

        if (schedule is null)
            throw new InvalidOperationException("No active schedule exists for this doctor, branch and day.");

        if (dto.Type == ScheduleExceptionType.ModifiedWorkingHours)
        {
            var workingDuration = (dto.EndTime!.Value.ToTimeSpan() - dto.StartTime!.Value.ToTimeSpan()).TotalMinutes;

            var slotDuration = dto.SlotDurationMinutes ?? schedule.SlotDurationMinutes;

            if (slotDuration <= 0 || slotDuration > workingDuration)
                throw new ArgumentException("Slot duration cannot exceed the modified working hours duration.");
        }

        var existingExceptions = await _scheduleRepository.GetExceptionsAsync(dto.DoctorId,dto.BranchId,dto.ExceptionDate,dto.ExceptionDate,cancellationToken);

        if (existingExceptions.Any(x => x.IsActive))
            throw new InvalidOperationException("An active exception already exists for this doctor, branch and date.");

        if (dto.Type == ScheduleExceptionType.Holiday)
        {
            var hasAppointments = await _appointmentRepository.HasBlockingAppointmentsOnDateAsync(dto.DoctorId,dto.BranchId,dto.ExceptionDate,cancellationToken);

            if (hasAppointments)
            {
                throw new InvalidOperationException(
                    "Cannot create a holiday because active appointments already exist on this date.");
            }
        }

        if (dto.Type == ScheduleExceptionType.ModifiedWorkingHours)
        {
            var hasAppointmentsOutsideHours =
                await _appointmentRepository.HasBlockingAppointmentsOutsideWorkingHoursAsync(dto.DoctorId,dto.BranchId,dto.ExceptionDate,dto.StartTime!.Value,dto.EndTime!.Value,cancellationToken);

            if (hasAppointmentsOutsideHours)
            {
                throw new InvalidOperationException(
                    "Cannot modify working hours because active appointments would fall outside the new working hours.");
            }
        }

        var scheduleException = new ScheduleException
        {
            DoctorId = dto.DoctorId,
            BranchId = dto.BranchId,
            ExceptionDate = dto.ExceptionDate,
            Type = dto.Type,
            StartTime = dto.StartTime,
            EndTime = dto.EndTime,
            SlotDurationMinutes = dto.SlotDurationMinutes,
            Reason = string.IsNullOrWhiteSpace(dto.Reason) ? null : dto.Reason.Trim()
        };

        await _scheduleRepository.AddExceptionAsync(scheduleException,cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return MapToDto(scheduleException);
    }

    private static ScheduleExceptionListDto MapToDto(ScheduleException entity)
    {
        return new ScheduleExceptionListDto
        {
            Id = entity.Id,
            DoctorId = entity.DoctorId,
            BranchId = entity.BranchId,
            ExceptionDate = entity.ExceptionDate,
            Type = entity.Type,
            StartTime = entity.StartTime,
            EndTime = entity.EndTime,
            SlotDurationMinutes = entity.SlotDurationMinutes,
            Reason = entity.Reason
        };
    }
}
