using MedCare.Application.Administration.DTOs;
using MedCare.Application.Administration.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
namespace MedCare.API.Controllers;
[ApiController, Route("api/administration/users"), Authorize(Policy="Users.Manage")]
public sealed class AdministrationUsersController(IAdministrationService service) : ControllerBase
{
    [HttpGet] public async Task<IActionResult> Get(CancellationToken ct) => Ok(await service.GetUsersAsync(ct));
    [HttpPost] public async Task<IActionResult> Create(CreateManagedUserDto dto, CancellationToken ct)
    { try { return CreatedAtAction(nameof(Get), new { }, await service.CreateUserAsync(dto,ct)); } catch (ArgumentException ex) { return BadRequest(new { message=ex.Message }); } catch (InvalidOperationException ex) { return Conflict(new { message=ex.Message }); } }
    [HttpPut("{userId:guid}/doctor")] public async Task<IActionResult> SetDoctor(Guid userId, UserDoctorDto dto, CancellationToken ct)
    { try { await service.SetUserDoctorAsync(userId,dto.DoctorId,ct); return NoContent(); } catch (KeyNotFoundException ex) { return NotFound(new { message=ex.Message }); } catch (ArgumentException ex) { return BadRequest(new { message=ex.Message }); } catch (InvalidOperationException ex) { return Conflict(new { message=ex.Message }); } }
    [HttpPut("{userId:guid}/branches")] public async Task<IActionResult> SetBranches(Guid userId, UserBranchesDto dto, CancellationToken ct)
    { try { await service.SetUserBranchesAsync(userId,dto.BranchIds ?? [],dto.PrimaryBranchId,ct); return NoContent(); } catch (KeyNotFoundException ex) { return NotFound(new { message=ex.Message }); } catch (ArgumentException ex) { return BadRequest(new { message=ex.Message }); } }
    [HttpPatch("{userId:guid}/status")] public async Task<IActionResult> SetStatus(Guid userId, UserStatusDto dto, CancellationToken ct)
    { try { await service.SetUserStatusAsync(userId,dto.IsActive,dto.IsLocked,ct); return NoContent(); } catch (KeyNotFoundException ex) { return NotFound(new { message=ex.Message }); } catch (ArgumentException ex) { return BadRequest(new { message=ex.Message }); } }
}
public sealed class UserStatusDto { public bool IsActive { get; set; } public bool IsLocked { get; set; } }
public sealed class UserDoctorDto { public Guid? DoctorId { get; set; } }
public sealed class UserBranchesDto { public List<Guid>? BranchIds { get; set; } public Guid? PrimaryBranchId { get; set; } }
