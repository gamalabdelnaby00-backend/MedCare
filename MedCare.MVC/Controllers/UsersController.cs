using MedCare.MVC.Models;
using MedCare.MVC.Services;
using Microsoft.AspNetCore.Mvc;

namespace MedCare.MVC.Controllers;

public sealed class UsersController(MedCareApiClient client) : MedCareController(client)
{
    public async Task<IActionResult> Index(CancellationToken ct)
        => View(await Api.GetOrThrowAsync<List<ManagedUserDto>>("api/administration/users", ct) ?? []);

    [HttpGet]
    public async Task<IActionResult> Create(CancellationToken ct)
    {
        ViewBag.Roles = await Api.GetOrThrowAsync<List<RoleDto>>("api/administration/roles", ct) ?? [];
        return View(new CreateUserRequest());
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CreateUserRequest model, CancellationToken ct)
    {
        try
        {
            await Api.SendAsync<ManagedUserDto>(HttpMethod.Post, "api/administration/users", model, ct);
            return Done("تمت إضافة المستخدم.", nameof(Index));
        }
        catch (ApiRequestException ex) { ModelState.AddModelError(string.Empty, ex.Message); }
        ViewBag.Roles = await Api.GetOrThrowAsync<List<RoleDto>>("api/administration/roles", ct) ?? [];
        return View(model);
    }

    // Branch access + doctor link. Sign-in claims are fixed at login, so the user must sign in again to see changes.
    [HttpGet]
    public async Task<IActionResult> Access(Guid id, CancellationToken ct)
    {
        var users = await Api.GetOrThrowAsync<List<ManagedUserDto>>("api/administration/users", ct) ?? [];
        var user = users.FirstOrDefault(x => x.Id == id);
        if (user is null) return NotFound();

        var (branches, _) = await LoadBranchesAsync(null, ct);
        var doctors = await Api.GetOrThrowAsync<List<DoctorFullDto>>("api/doctors", ct) ?? [];
        var takenByOthers = users.Where(x => x.Id != id && x.DoctorId is not null).Select(x => x.DoctorId!.Value).ToHashSet();

        ViewBag.Branches = branches.Where(x => x.IsActive).ToList();
        ViewBag.Doctors = doctors.Where(x => x.IsActive && !takenByOthers.Contains(x.Id)).OrderBy(x => x.FullName).ToList();
        return View(user);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Access(Guid id, List<Guid>? branchIds, Guid? primaryBranchId, Guid? doctorId, CancellationToken ct)
    {
        await Api.SendNoContentAsync(HttpMethod.Put, $"api/administration/users/{id}/branches", new { BranchIds = branchIds ?? [], PrimaryBranchId = primaryBranchId }, ct);
        await Api.SendNoContentAsync(HttpMethod.Put, $"api/administration/users/{id}/doctor", new { DoctorId = doctorId }, ct);
        return Done("تم حفظ فروع المستخدم وربطه بالطبيب. يلزم تسجيل دخول المستخدم من جديد.", nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SetStatus(Guid id, bool isActive, bool isLocked, CancellationToken ct)
    {
        await Api.SendNoContentAsync(HttpMethod.Patch, $"api/administration/users/{id}/status", new { IsActive = isActive, IsLocked = isLocked }, ct);
        return Done("تم تحديث حالة المستخدم.", nameof(Index));
    }
}
