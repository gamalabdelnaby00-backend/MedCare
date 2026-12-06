using MedCare.MVC.Models;
using MedCare.MVC.Services;
using Microsoft.AspNetCore.Mvc;

namespace MedCare.MVC.Controllers;

public sealed class ServicesController(MedCareApiClient client) : MedCareController(client)
{
    public async Task<IActionResult> Index(Guid? branchId, CancellationToken ct)
    {
        var (branches, selected) = await LoadBranchesAsync(branchId, ct);
        ViewBag.Branches = branches; ViewBag.SelectedBranch = selected;
        ViewBag.BranchServices = selected == Guid.Empty ? new List<BranchServiceFullDto>() : await Api.GetOrThrowAsync<List<BranchServiceFullDto>>($"api/branchservices/branch/{selected}", ct) ?? [];
        return View(await Api.GetOrThrowAsync<List<ClinicServiceDto>>("api/clinicservices", ct) ?? []);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateService(CreateClinicServiceRequest model, Guid branchId, CancellationToken ct)
    {
        await Api.SendAsync<ClinicServiceDto>(HttpMethod.Post, "api/clinicservices", model, ct);
        return Done("تمت إضافة الخدمة.", nameof(Index), new { branchId });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateBranchService(CreateBranchServiceRequest model, CancellationToken ct)
    {
        await Api.SendAsync<BranchServiceFullDto>(HttpMethod.Post, "api/branchservices", model, ct);
        return Done("تم ربط الخدمة بالفرع وتحديد سعرها.", nameof(Index), new { branchId = model.BranchId });
    }
}
