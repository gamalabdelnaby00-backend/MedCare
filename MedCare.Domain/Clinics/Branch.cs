using MedCare.Domain.Common;
using MedCare.Domain.Queues;
using MedCare.Domain.Schedules;
using MedCare.Domain.Services;

namespace MedCare.Domain.Clinics;

public class Branch : BaseEntity
{
    public Guid ClinicId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Address { get; set; }
    public string? PhoneNumber { get; set; }
    public string? City { get; set; }
    public string? Notes { get; set; }
    public Clinic Clinic { get; set; } = null!;
    public ICollection<ScheduleDay> WorkSchedules { get; set; } = [];
    public ICollection<ScheduleException> ScheduleExceptions { get; set; } = [];
    public ICollection<BranchService> Services { get; set; } = [];
    public ICollection<BranchSpecialty> Specialties { get; set; } = [];
    public ICollection<QueueTicket> QueueTickets { get; set; } = [];
}