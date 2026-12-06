using MedCare.Application.Administration.DTOs;
using MedCare.Application.Administration.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
namespace MedCare.API.Controllers;
[ApiController, Route("api/administration/roles"), Authorize(Policy="Roles.Manage")]
public sealed class AdministrationRolesController(IAdministrationService service) : ControllerBase
{
    [HttpGet] public async Task<IActionResult> Get(CancellationToken ct) => Ok(await service.GetRolesAsync(ct));
    [HttpPost] public async Task<IActionResult> Create(CreateRoleDto dto, CancellationToken ct)
    { try { return Ok(await service.CreateRoleAsync(dto,ct)); } catch (ArgumentException ex) { return BadRequest(new { message=ex.Message }); } catch (InvalidOperationException ex) { return Conflict(new { message=ex.Message }); } }
    [HttpGet("permissions/catalog")] public async Task<IActionResult> GetPermissions(CancellationToken ct) => Ok(await service.GetPermissionsAsync(ct));
    [HttpPut("{roleId:guid}/permissions")] public async Task<IActionResult> SetPermissions(Guid roleId, SetRolePermissionsDto dto, CancellationToken ct)
    { try { return Ok(await service.SetRolePermissionsAsync(roleId,dto.PermissionIds,ct)); } catch (KeyNotFoundException ex) { return NotFound(new { message=ex.Message }); } catch (ArgumentException ex) { return BadRequest(new { message=ex.Message }); } }
}
public sealed class SetRolePermissionsDto { public List<Guid> PermissionIds { get; set; } = []; }
