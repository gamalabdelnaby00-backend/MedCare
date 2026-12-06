using MedCare.Domain.Appointments;
using MedCare.Domain.Queues;

namespace MedCare.Application.DoctorWorkspace.DTOs;

public class DoctorWorkspaceDto
{
    public Guid DoctorId { get; set; }
    public DateOnly Date { get; set; }

    /// <summary>Today's appointments excluding cancelled/rejected ones.</summary>
    public int Total { get; set; }
    /// <summary>Pending/confirmed: the patient has not arrived yet.</summary>
    public int Scheduled { get; set; }
    /// <summary>Checked in and waiting for the doctor.</summary>
    public int Waiting { get; set; }
    public int InProgress { get; set; }
    public int Completed { get; set; }
    public int NoShow { get; set; }

    public List<DoctorWorkspaceAppointmentDto> Today { get; set; } = [];
    /// <summary>The next 7 days after the selected date.</summary>
    public List<DoctorWorkspaceAppointmentDto> Upcoming { get; set; } = [];
}

public class DoctorWorkspaceAppointmentDto
{
    public Guid AppointmentId { get; set; }
    public string? ReferenceNumber { get; set; }
    public Guid PatientId { get; set; }
    public string PatientName { get; set; } = string.Empty;
    public int? PatientNumber { get; set; }
    public Guid BranchId { get; set; }
    public string? BranchName { get; set; }
    public DateTime StartAt { get; set; }
    public DateTime EndAt { get; set; }
    public AppointmentStatus Status { get; set; }
    public int? QueueNumber { get; set; }
    public QueueStatus? QueueStatus { get; set; }
    /// <summary>True when a medical visit was already recorded for this appointment.</summary>
    public bool HasVisit { get; set; }
}
