
using MedCare.Domain.Clinics;

namespace MedCare.Domain.Users;

public class UserBranch
{
    public Guid UserId { get; set; }
    public Guid BranchId { get; set; }

    public bool IsPrimary { get; set; }
    public bool IsActive { get; set; } = true;

    public User User { get; set; } = null!;
    public Branch Branch { get; set; } = null!;
}
