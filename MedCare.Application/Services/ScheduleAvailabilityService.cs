using MedCare.Application.Appointments.Interfaces;
using MedCare.Application.Schedules.Interfaces;
using MedCare.Domain.Appointments;
using MedCare.Domain.Schedules;

namespace MedCare.Application.Schedules.Services;

public class ScheduleAvailabilityService : IScheduleAvailabilityService
{
    private readonly IScheduleRepository _scheduleRepository;
    private readonly IAppointmentRepository _appointmentRepository;

    public ScheduleAvailabilityService(IScheduleRepository scheduleRepository,IAppointmentRepository appointmentRepository)
    {
        _scheduleRepository = scheduleRepository;
        _appointmentRepository = appointmentRepository;
    }

    public async Task<IReadOnlyList<DateTime>> GetAvailableSlotsAsync(Guid doctorId,Guid branchId,DateOnly date,CancellationToken cancellationToken = default)
    {
        if (doctorId == Guid.Empty || branchId == Guid.Empty)
            throw new ArgumentException("Doctor and branch are required.");

        var schedules = await _scheduleRepository.GetByDoctorAndBranchAsync(doctorId,branchId,cancellationToken);

        var schedule = schedules.FirstOrDefault(x => x.IsActive && x.DayOfWeek == date.DayOfWeek);

        if (schedule is null)
            return Array.Empty<DateTime>();

        var exceptions = await _scheduleRepository.GetExceptionsAsync(doctorId,branchId,date,date,cancellationToken);

        var exception = exceptions.FirstOrDefault(x => x.IsActive);

        if (exception?.Type == ScheduleExceptionType.Holiday)
            return Array.Empty<DateTime>();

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

        if (slotDurationMinutes <= 0 || workingStart >= workingEnd)
            return Array.Empty<DateTime>();

        var workingStartTime = workingStart.ToTimeSpan();
        var workingEndTime = workingEnd.ToTimeSpan();
        var slotDuration = TimeSpan.FromMinutes(slotDurationMinutes);

        var workingDuration = workingEndTime - workingStartTime;

        if (slotDuration > workingDuration)
            return Array.Empty<DateTime>();

        var appointments = await _appointmentRepository.GetByDateAsync(branchId,date.ToDateTime(TimeOnly.MinValue),cancellationToken);

        var doctorAppointments = appointments
            .Where(x => x.DoctorId == doctorId && x.IsActive &&
                x.Status != AppointmentStatus.Cancelled && x.Status != AppointmentStatus.Rejected).ToList();

        var availableSlots = new List<DateTime>();

        var currentTime = workingStartTime;

        while (currentTime + slotDuration <= workingEndTime)
        {
            var slotStart = TimeOnly.FromTimeSpan(currentTime);
            var slotEnd = TimeOnly.FromTimeSpan(currentTime + slotDuration);

            var hasBreakConflict = schedule.Breaks.Any(x => slotStart < x.EndTime && slotEnd > x.StartTime);

            var slotStartDateTime = date.ToDateTime(slotStart);
            var slotEndDateTime = date.ToDateTime(slotEnd);

            var hasAppointmentConflict = doctorAppointments.Any(x => slotStartDateTime < x.EndAt && slotEndDateTime > x.StartAt);

            if (!hasBreakConflict && !hasAppointmentConflict)
                availableSlots.Add(slotStartDateTime);

            currentTime += slotDuration;
        }

        return availableSlots;
    }
}
