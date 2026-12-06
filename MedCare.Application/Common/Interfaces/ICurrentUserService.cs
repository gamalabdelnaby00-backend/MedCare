namespace MedCare.Application.Common.Interfaces;

/// <summary>Identity of the user performing the current operation (null when anonymous/background).</summary>
public interface ICurrentUserService
{
    Guid? UserId { get; }
    string? UserName { get; }

    /// <summary>Doctor profile linked to the signed-in account (from the doctor_id claim), if any.</summary>
    Guid? DoctorId { get; }
}
