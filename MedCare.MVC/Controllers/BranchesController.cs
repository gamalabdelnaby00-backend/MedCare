using MedCare.MVC.Models;
using MedCare.MVC.Services;
using Microsoft.AspNetCore.Mvc;

namespace MedCare.MVC.Controllers;

public sealed class BranchesController(MedCareApiClient client) : MedCareController(client)
{
    public async Task<IActionResult> Index(CancellationToken ct)
    {
        var (branches, _) = await LoadBranchesAsync(null, ct);
        return View(branches);
    }

    [HttpGet]
    public IActionResult Create() => View(new CreateBranchRequest());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CreateBranchRequest model, CancellationToken ct)
    {
        model.ClinicId = await ClinicIdAsync(ct);
        try
        {
            await Api.SendAsync<BranchDto>(HttpMethod.Post, "api/branches", model, ct);
            return Done("تمت إضافة الفرع.", nameof(Index));
        }
        catch (ApiRequestException ex) { ModelState.AddModelError(string.Empty, ex.Message); }
        return View(model);
    }

    public async Task<IActionResult> Specialties(Guid id, CancellationToken ct)
    {
        var branch = await Api.GetOrThrowAsync<BranchDto>($"api/branches/{id}", ct);
        if (branch is null) return NotFound();
        ViewBag.Branch = branch;
        var enabled = await Api.GetOrThrowAsync<List<SpecialtyDto>>($"api/branches/{id}/specialties", ct) ?? [];
        var clinicId = await ClinicIdAsync(ct);
        var all = clinicId == Guid.Empty ? [] : await TryGetAsync<List<SpecialtyItemDto>>($"api/specialties/clinic/{clinicId}", ct) ?? [];
        var enabledIds = enabled.Where(x => x.IsActive).Select(x => x.SpecialtyId).ToHashSet();
        ViewBag.Available = all.Where(x => x.IsActive && !enabledIds.Contains(x.Id)).ToList();
        return View(enabled);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> AddSpecialty(Guid branchId, Guid specialtyId, CancellationToken ct)
    {
        await Api.SendNoContentAsync(HttpMethod.Post, $"api/branches/{branchId}/specialties/{specialtyId}", null, ct);
        return Done("تم تفعيل التخصص في الفرع.", nameof(Specialties), new { id = branchId });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SetSpecialtyStatus(Guid branchId, Guid specialtyId, bool isActive, CancellationToken ct)
    {
        await Api.SendAsync<SpecialtyDto>(HttpMethod.Put, $"api/branches/{branchId}/specialties/{specialtyId}/status", new { IsActive = isActive }, ct);
        return Done("تم تحديث حالة التخصص.", nameof(Specialties), new { id = branchId });
    }
}
