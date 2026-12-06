using MedCare.Application.DoctorWorkspace.DTOs;

namespace MedCare.Application.DoctorWorkspace.Interfaces;

public interface IDoctorWorkspaceService
{
    /// <summary>Workspace of the doctor linked to the signed-in account. The doctor is never taken from the request.</summary>
    Task<DoctorWorkspaceDto> GetAsync(DateOnly? date, Guid? branchId, CancellationToken cancellationToken = default);
}
