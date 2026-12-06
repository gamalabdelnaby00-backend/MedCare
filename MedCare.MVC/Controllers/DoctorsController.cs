using MedCare.MVC.Models;
using MedCare.MVC.Services;
using Microsoft.AspNetCore.Mvc;

namespace MedCare.MVC.Controllers;

public sealed class DoctorsController(MedCareApiClient client) : MedCareController(client)
{
    public async Task<IActionResult> Index(CancellationToken ct)
    {
        var doctors = await Api.GetOrThrowAsync<List<DoctorFullDto>>("api/doctors", ct) ?? [];
        ViewBag.Branches = (await LoadBranchesAsync(null, ct)).Branches.ToDictionary(x => x.Id, x => x.Name);
        return View(doctors);
    }

    [HttpGet]
    public async Task<IActionResult> Create(CancellationToken ct)
    {
        await FillLookups(ct);
        return View(new SaveDoctorRequest());
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(SaveDoctorRequest model, bool enableSpecialty, CancellationToken ct)
    {
        try
        {
            if (enableSpecialty) await EnsureSpecialtyEnabledAsync(model.SpecialtyId, model.BranchIds, ct);
            await Api.SendAsync<DoctorFullDto>(HttpMethod.Post, "api/doctors", new { model.FullName, model.ProfessionalTitle, model.Biography, model.PhoneNumber, model.Email, model.LicenseNumber, model.SpecialtyId, model.BranchIds }, ct);
            return Done("تمت إضافة الطبيب.", nameof(Index));
        }
        catch (ApiRequestException ex) { ModelState.AddModelError(string.Empty, ex.Message); }
        await FillLookups(ct);
        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Edit(Guid id, CancellationToken ct)
    {
        var d = await Api.GetOrThrowAsync<DoctorFullDto>($"api/doctors/{id}", ct);
        if (d is null) return NotFound();
        await FillLookups(ct);
        ViewBag.DoctorId = id;
        return View(new SaveDoctorRequest { FullName = d.FullName, ProfessionalTitle = d.ProfessionalTitle, PhoneNumber = d.PhoneNumber, Email = d.Email, SpecialtyId = d.SpecialtyId, BranchIds = d.BranchIds, IsActive = d.IsActive });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(Guid id, SaveDoctorRequest model, bool enableSpecialty, CancellationToken ct)
    {
        try
        {
            if (enableSpecialty) await EnsureSpecialtyEnabledAsync(model.SpecialtyId, model.BranchIds, ct);
            await Api.SendAsync<DoctorFullDto>(HttpMethod.Put, $"api/doctors/{id}", new { model.FullName, model.ProfessionalTitle, model.Biography, model.PhoneNumber, model.Email, model.LicenseNumber, model.SpecialtyId, model.BranchIds, model.IsActive }, ct);
            return Done("تم حفظ بيانات الطبيب.", nameof(Index));
        }
        catch (ApiRequestException ex) { ModelState.AddModelError(string.Empty, ex.Message); }
        await FillLookups(ct);
        ViewBag.DoctorId = id;
        return View(model);
    }

    /// <summary>Enables the specialty in each selected branch where it is not active yet (adds it or re-activates it).</summary>
    private async Task EnsureSpecialtyEnabledAsync(Guid specialtyId, IEnumerable<Guid> branchIds, CancellationToken ct)
    {
        if (specialtyId == Guid.Empty) return;
        foreach (var branchId in branchIds.Distinct())
        {
            var enabled = await Api.GetOrThrowAsync<List<SpecialtyDto>>($"api/branches/{branchId}/specialties", ct) ?? [];
            if (enabled.Any(x => x.SpecialtyId == specialtyId && x.IsActive)) continue;
            await Api.SendNoContentAsync(HttpMethod.Post, $"api/branches/{branchId}/specialties/{specialtyId}", null, ct);
        }
    }

    private async Task FillLookups(CancellationToken ct)
    {
        var (branches, _) = await LoadBranchesAsync(null, ct);
        ViewBag.Branches = branches;
        // Every active specialty of the clinic (not only those already enabled in a branch), so a doctor can be added
        // before the specialty is enabled in the branch.
        var clinicId = await ClinicIdAsync(ct);
        var all = clinicId == Guid.Empty ? [] : await TryGetAsync<List<SpecialtyItemDto>>($"api/specialties/clinic/{clinicId}", ct) ?? [];
        var specialties = all.Where(x => x.IsActive).ToDictionary(x => x.Id, x => $"{x.Name} ({x.DepartmentName})");
        ViewBag.Specialties = specialties;
    }
}
