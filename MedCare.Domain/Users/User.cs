using MedCare.Domain.Common;
using MedCare.Domain.Doctors;
namespace MedCare.Domain.Users;
public class User : BaseEntity
{
    public string UserName { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string? Email { get; set; }
    public string? PhoneNumber { get; set; }
    public string PasswordHash { get; set; } = string.Empty;
    public bool IsLocked { get; set; }
    public DateTime? LastLoginAt { get; set; }
    /// <summary>The doctor profile this account belongs to (null for non-doctor accounts). One doctor = at most one account.</summary>
    public Guid? DoctorId { get; set; }
    public Doctor? Doctor { get; set; }
    public ICollection<UserRole> UserRoles { get; set; } = new List<UserRole>();
    public ICollection<UserBranch> UserBranches { get; set; } = new List<UserBranch>();
}
