using MedCare.MVC.Models;
using MedCare.MVC.Services;
using Microsoft.AspNetCore.Mvc;

namespace MedCare.MVC.Controllers;

public sealed class RolesController(MedCareApiClient client) : MedCareController(client)
{
    public async Task<IActionResult> Index(CancellationToken ct)
        => View(await Api.GetOrThrowAsync<List<RoleDto>>("api/administration/roles", ct) ?? []);

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CreateRoleRequest model, CancellationToken ct)
    {
        await Api.SendAsync<RoleDto>(HttpMethod.Post, "api/administration/roles", model, ct);
        return Done("تمت إضافة الدور.", nameof(Index));
    }

    public async Task<IActionResult> Permissions(Guid id, CancellationToken ct)
    {
        var roles = await Api.GetOrThrowAsync<List<RoleDto>>("api/administration/roles", ct) ?? [];
        var role = roles.FirstOrDefault(x => x.Id == id);
        if (role is null) return NotFound();
        ViewBag.Catalog = await Api.GetOrThrowAsync<List<PermissionItemDto>>("api/administration/roles/permissions/catalog", ct) ?? [];
        return View(role);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Permissions(Guid id, List<Guid>? permissionIds, CancellationToken ct)
    {
        await Api.SendAsync<RoleDto>(HttpMethod.Put, $"api/administration/roles/{id}/permissions", new { PermissionIds = permissionIds ?? [] }, ct);
        return Done("تم حفظ صلاحيات الدور.", nameof(Index));
    }
}
