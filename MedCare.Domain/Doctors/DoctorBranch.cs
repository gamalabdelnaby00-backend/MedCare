namespace MedCare.Domain.Doctors;
using MedCare.Domain.Clinics;
public class DoctorBranch
{
    public Guid DoctorId { get; set; }
    public Guid BranchId { get; set; }
    public Doctor Doctor { get; set; } = null!;
    public Branch Branch { get; set; } = null!;
}
