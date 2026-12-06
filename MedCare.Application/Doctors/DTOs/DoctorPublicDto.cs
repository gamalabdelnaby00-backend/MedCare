namespace MedCare.Application.Doctors.DTOs;

/// <summary>
/// البيانات المسموح بعرضها للزائر في الصفحة العامة للطبيب.
/// لا تتضمن البريد الإلكتروني أو حالة التفعيل أو بيانات الترخيص.
/// </summary>
public class DoctorPublicDto
{
    public Guid Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string? ProfessionalTitle { get; set; }
    public string? Biography { get; set; }
    public string? PhoneNumber { get; set; }
    public string? ProfileImageKey { get; set; }
    public List<Guid> BranchIds { get; set; } = new();
}
