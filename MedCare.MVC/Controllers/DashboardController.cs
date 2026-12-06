using MedCare.MVC.Models;
using MedCare.MVC.Services;
using Microsoft.AspNetCore.Mvc;
namespace MedCare.MVC.Controllers;
public sealed class DashboardController(MedCareApiClient api) : Controller
{
    public async Task<IActionResult> Index(Guid? branchId, CancellationToken ct)
    {
        if (HttpContext.Session.GetString("AccessToken") is null) return RedirectToAction("Login", "Account");
        try
        {
            var clinics = await api.GetAsync<List<ClinicDto>>("api/clinics", ct) ?? [];
            var clinicId = clinics.FirstOrDefault()?.Id ?? Guid.Empty;
            var branches = clinicId == Guid.Empty ? [] : await api.GetAsync<List<BranchDto>>($"api/branches/clinic/{clinicId}", ct) ?? [];
            var selected = branchId ?? branches.FirstOrDefault(x => x.IsActive)?.Id ?? Guid.Empty;
            DashboardDto? report = null;
            if (selected != Guid.Empty) report = await api.GetAsync<DashboardDto>($"api/reports/dashboard?BranchId={selected}&StartDate={DateTime.Today:yyyy-MM-dd}&EndDate={DateTime.Today:yyyy-MM-dd}", ct);
            var appointments = selected == Guid.Empty ? [] : await api.GetAsync<List<AppointmentDto>>($"api/appointments/branch/{selected}?date={DateTime.Today:yyyy-MM-dd}", ct) ?? [];
            ViewBag.Branches = branches; ViewBag.SelectedBranch = selected;
            ViewBag.Error = report is null ? "لا تتوفر بيانات لوحة اليوم لهذا الفرع أو أن الحساب لا يمتلك صلاحية التقارير." : null;
            return View((report ?? new DashboardDto(), appointments));
        }
        catch (ApiUnauthorizedException) { HttpContext.Session.Clear(); return RedirectToAction("Login", "Account"); }
        catch (HttpRequestException) { ViewBag.Error = "تعذر الاتصال بالـ API."; return View((new DashboardDto(), new List<AppointmentDto>())); }
    }
}
