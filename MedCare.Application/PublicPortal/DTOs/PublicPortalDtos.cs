namespace MedCare.Application.PublicPortal.DTOs;

public sealed class PublicClinicProfileDto
{
    public Guid ClinicId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? PhoneNumber { get; set; }
    public string? Email { get; set; }
    public List<PublicBranchDto> Branches { get; set; } = [];
    public List<PublicDoctorDto> Doctors { get; set; } = [];
}

public sealed class PublicBranchDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Address { get; set; }
    public string? City { get; set; }
    public string? PhoneNumber { get; set; }
    public List<PublicServiceDto> Services { get; set; } = [];
}

public sealed class PublicDoctorDto
{
    public Guid Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string? ProfessionalTitle { get; set; }
    public string? Biography { get; set; }
    public string? ProfileImageKey { get; set; }
    public List<string> Specialties { get; set; } = [];
    public List<Guid> BranchIds { get; set; } = [];
}

public sealed class PublicServiceDto
{
    public Guid BranchServiceId { get; set; }
    public Guid ClinicServiceId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public decimal Price { get; set; }
    public int DurationMinutes { get; set; }
}

public sealed class PublicTimeSlotDto
{
    public DateTime StartAt { get; set; }
    public DateTime EndAt { get; set; }
}

public sealed class PublicBookingResponseDto
{
    public Guid AppointmentId { get; set; }
    public int PatientNumber { get; set; }
    public DateTime StartAt { get; set; }
    public decimal ServicePrice { get; set; }
    public string Status { get; set; } = "Pending";
    public string Message { get; set; } = "تم استلام طلب الحجز، وسيتم التواصل معك لتأكيد الموعد.";
}
