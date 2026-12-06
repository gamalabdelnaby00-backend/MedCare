using MedCare.Application.Common.Interfaces;
using MedCare.Application.Clinics.Interfaces;
using MedCare.Application.Doctors.Interfaces;
using MedCare.Application.Schedules.DTOs;
using MedCare.Application.Schedules.Interfaces;
using MedCare.Domain.Schedules;

namespace MedCare.Application.Schedules.Services;
public class ScheduleDayService : IScheduleDayService
{
    private readonly IScheduleRepository _scheduleRepository;
    private readonly IDoctorRepository _doctorRepository;
    private readonly IBranchRepository _branchRepository;
    private readonly IUnitOfWork _unitOfWork;

    public ScheduleDayService(IScheduleRepository scheduleRepository,IDoctorRepository doctorRepository,
        IBranchRepository branchRepository,IUnitOfWork unitOfWork)
    {
        _scheduleRepository = scheduleRepository;
        _doctorRepository = doctorRepository;
        _branchRepository = branchRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<ScheduleDayListDto?> GetByIdAsync(Guid id,CancellationToken cancellationToken = default)
    {
        var schedule = await _scheduleRepository.GetByIdAsync(id, cancellationToken);
        return schedule is null ? null : MapToDto(schedule);
    }
    public async Task<IReadOnlyList<ScheduleDayListDto>> GetByBranchAsync(Guid branchId,CancellationToken cancellationToken = default)
    {
        var schedules = await _scheduleRepository.GetByBranchAsync(branchId, cancellationToken);
        return schedules.Select(MapToDto).ToList();
    }

    public async Task<ScheduleDayListDto> CreateAsync(CreateScheduleDayDto dto,CancellationToken cancellationToken = default)
    {
        if (dto.DoctorId == Guid.Empty)
            throw new ArgumentException("DoctorId is required.");

        if (dto.BranchId == Guid.Empty)
            throw new ArgumentException("BranchId is required.");

        if (!Enum.IsDefined(typeof(DayOfWeek), dto.DayOfWeek))
            throw new ArgumentException("Invalid day of week.");

        if (dto.StartTime >= dto.EndTime)
            throw new ArgumentException("End time must be later than start time.");

        if (dto.SlotDurationMinutes < 1 || dto.SlotDurationMinutes > 1440)
            throw new ArgumentException("Slot duration must be between 1 and 1440 minutes.");

        var workingDuration = (dto.EndTime.ToTimeSpan() - dto.StartTime.ToTimeSpan()).TotalMinutes;

        if (dto.SlotDurationMinutes > workingDuration)
            throw new ArgumentException("Slot duration cannot exceed the working hours duration.");

        var doctor = await _doctorRepository.GetByIdAsync(dto.DoctorId, cancellationToken);

        if (doctor is null || !doctor.IsActive)
            throw new InvalidOperationException("Doctor was not found or is inactive.");

        var branch = await _branchRepository.GetByIdAsync(dto.BranchId, cancellationToken);

        if (branch is null || !branch.IsActive)
            throw new InvalidOperationException("Branch was not found or is inactive.");

        var doctorBelongsToBranch = doctor.Branches.Any(x => x.BranchId == dto.BranchId);

        if (!doctorBelongsToBranch)
            throw new InvalidOperationException("Doctor is not assigned to this branch.");

        var alreadyExists =
            await _scheduleRepository.ExistsForDoctorBranchDayAsync(
                dto.DoctorId,
                dto.BranchId,
                dto.DayOfWeek,
                cancellationToken);

        if (alreadyExists)
            throw new InvalidOperationException("A schedule already exists for this doctor, branch and day.");

        var schedule = new ScheduleDay
        {
            DoctorId = dto.DoctorId,
            BranchId = dto.BranchId,
            DayOfWeek = dto.DayOfWeek,
            StartTime = dto.StartTime,
            EndTime = dto.EndTime,
            SlotDurationMinutes = dto.SlotDurationMinutes,
            IsActive = true
        };

        await _scheduleRepository.AddScheduleDayAsync(schedule, cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var savedSchedule = await _scheduleRepository.GetByIdAsync(schedule.Id, cancellationToken);

        if (savedSchedule is null)
            throw new InvalidOperationException("Failed to retrieve the created schedule.");

        return MapToDto(savedSchedule);
    }

    private static ScheduleDayListDto MapToDto(ScheduleDay schedule)
    {
        return new ScheduleDayListDto
        {
            Id = schedule.Id,
            DoctorId = schedule.DoctorId,
            DoctorName = schedule.Doctor.FullName,
            BranchId = schedule.BranchId,
            BranchName = schedule.Branch.Name,
            DayOfWeek = schedule.DayOfWeek,
            StartTime = schedule.StartTime,
            EndTime = schedule.EndTime,
            SlotDurationMinutes = schedule.SlotDurationMinutes,
            IsActive = schedule.IsActive
        };
    }
}