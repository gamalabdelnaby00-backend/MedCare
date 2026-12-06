using MedCare.MVC.Models;
using MedCare.MVC.Services;
using Microsoft.AspNetCore.Mvc;
namespace MedCare.MVC.Controllers;
public sealed class ReportsController(MedCareApiClient api) : Controller
{
    public async Task<IActionResult> Index(Guid? branchId, DateTime? startDate, DateTime? endDate, CancellationToken ct)
    {
        if (HttpContext.Session.GetString("AccessToken") is null) return RedirectToAction("Login", "Account");
        var clinics = await api.GetAsync<List<ClinicDto>>("api/clinics", ct) ?? [];
        var clinicId = clinics.FirstOrDefault()?.Id ?? Guid.Empty;
        var branches = clinicId == Guid.Empty ? [] : await api.GetAsync<List<BranchDto>>($"api/branches/clinic/{clinicId}", ct) ?? [];
        var branch = branchId ?? branches.FirstOrDefault(x => x.IsActive)?.Id ?? Guid.Empty;
        var start = startDate ?? DateTime.Today; var end = endDate ?? DateTime.Today;
        DashboardDto? data = branch == Guid.Empty ? null : await api.GetAsync<DashboardDto>($"api/reports/dashboard?BranchId={branch}&StartDate={start:yyyy-MM-dd}&EndDate={end:yyyy-MM-dd}", ct);
        ViewBag.Branches = branches; ViewBag.SelectedBranch = branch; ViewBag.StartDate = start; ViewBag.EndDate = end;
        ViewBag.Error = data is null ? "لا توجد بيانات متاحة أو لا يمتلك الحساب صلاحية Reports.View." : null;
        return View(data ?? new DashboardDto());
    }
}
