using MedCare.Application.Appointments.Interfaces;
using MedCare.Application.Common.Interfaces;
using MedCare.Application.DoctorWorkspace.DTOs;
using MedCare.Application.DoctorWorkspace.Interfaces;
using MedCare.Application.MedicalRecords.Interfaces;
using MedCare.Domain.Appointments;

namespace MedCare.Application.DoctorWorkspace.Services;

public class DoctorWorkspaceService : IDoctorWorkspaceService
{
    private readonly IAppointmentRepository _appointmentRepository;
    private readonly IMedicalRecordRepository _medicalRecordRepository;
    private readonly ICurrentUserService _currentUser;

    public DoctorWorkspaceService(
        IAppointmentRepository appointmentRepository,
        IMedicalRecordRepository medicalRecordRepository,
        ICurrentUserService currentUser)
    {
        _appointmentRepository = appointmentRepository;
        _medicalRecordRepository = medicalRecordRepository;
        _currentUser = currentUser;
    }

    public async Task<DoctorWorkspaceDto> GetAsync(DateOnly? date, Guid? branchId, CancellationToken cancellationToken = default)
    {
        var doctorId = _currentUser.DoctorId
            ?? throw new InvalidOperationException("This account is not linked to a doctor profile.");

        var day = date ?? DateOnly.FromDateTime(DateTime.Today);
        var from = day.ToDateTime(TimeOnly.MinValue);

        // Branch visibility is enforced by the repository; the doctor comes from the signed-in account only.
        var today = (await _appointmentRepository.GetByDoctorAsync(doctorId, from, from.AddDays(1), branchId, cancellationToken))
            .Where(IsLive)
            .OrderBy(x => x.StartAt)
            .ToList();

        var upcoming = (await _appointmentRepository.GetByDoctorAsync(doctorId, from.AddDays(1), from.AddDays(8), branchId, cancellationToken))
            .Where(IsLive)
            .OrderBy(x => x.StartAt)
            .ToList();

        var result = new DoctorWorkspaceDto
        {
            DoctorId = doctorId,
            Date = day,
            Total = today.Count,
            Scheduled = today.Count(x => x.Status is AppointmentStatus.Pending or AppointmentStatus.Confirmed),
            Waiting = today.Count(x => x.Status == AppointmentStatus.CheckedIn),
            InProgress = today.Count(x => x.Status == AppointmentStatus.InProgress),
            Completed = today.Count(x => x.Status == AppointmentStatus.Completed),
            NoShow = today.Count(x => x.Status == AppointmentStatus.NoShow)
        };

        foreach (var appointment in today)
        {
            var item = Map(appointment);
            if (appointment.Status is AppointmentStatus.CheckedIn or AppointmentStatus.InProgress or AppointmentStatus.Completed)
                item.HasVisit = await _medicalRecordRepository.HasVisitForAppointmentAsync(appointment.Id, cancellationToken);
            result.Today.Add(item);
        }

        result.Upcoming.AddRange(upcoming.Select(Map));
        return result;
    }

    private static bool IsLive(Appointment appointment)
        => appointment.IsActive && appointment.Status is not (AppointmentStatus.Cancelled or AppointmentStatus.Rejected);

    private static DoctorWorkspaceAppointmentDto Map(Appointment appointment) => new()
    {
        AppointmentId = appointment.Id,
        ReferenceNumber = appointment.ReferenceNumber is null ? null : $"MC-{appointment.ReferenceNumber}",
        PatientId = appointment.PatientId,
        PatientName = appointment.Patient?.FullName ?? string.Empty,
        PatientNumber = appointment.Patient?.PatientNumber,
        BranchId = appointment.BranchId,
        BranchName = appointment.Branch?.Name,
        StartAt = appointment.StartAt,
        EndAt = appointment.EndAt,
        Status = appointment.Status,
        QueueNumber = appointment.QueueTicket?.QueueNumber,
        QueueStatus = appointment.QueueTicket?.Status
    };
}
