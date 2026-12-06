using MedCare.MVC.Models;
using MedCare.MVC.Services;
using Microsoft.AspNetCore.Mvc;

namespace MedCare.MVC.Controllers;

public sealed class DoctorController(MedCareApiClient client) : MedCareController(client)
{
    public async Task<IActionResult> Index(DateTime? date, Guid? branchId, CancellationToken ct)
    {
        var day = (date ?? DateTime.Today).Date;
        var url = $"api/doctor-workspace/today?date={day:yyyy-MM-dd}" + (branchId is null || branchId == Guid.Empty ? "" : $"&branchId={branchId}");
        ViewBag.Date = day; ViewBag.BranchId = branchId;
        ViewBag.Branches = (await LoadBranchesAsync(null, ct)).Branches;
        // Follow-ups waiting for this doctor (the API limits a doctor account to its own).
        ViewBag.FollowUpOverdue = (await TryGetAsync<List<FollowUpItemDto>>("api/followups?bucket=overdue", ct) ?? []).Count;
        ViewBag.FollowUpToday = (await TryGetAsync<List<FollowUpItemDto>>("api/followups?bucket=today", ct) ?? []).Count;
        try
        {
            return View(await Api.GetOrThrowAsync<DoctorWorkspaceDto>(url, ct) ?? new DoctorWorkspaceDto());
        }
        catch (ApiRequestException ex) when (ex.StatusCode == 403)
        {
            // Signed in without a linked doctor profile (or without the workspace permission).
            ViewBag.Unlinked = true;
            return View(new DoctorWorkspaceDto());
        }
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Start(Guid id, DateTime date, Guid? branchId, CancellationToken ct)
    {
        await Api.SendAsync<AppointmentDto>(HttpMethod.Put, $"api/appointments/{id}/start", null, ct);
        return RedirectToAction(nameof(Index), new { date = date.ToString("yyyy-MM-dd"), branchId });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Finish(Guid id, DateTime date, Guid? branchId, CancellationToken ct)
    {
        await Api.SendAsync<AppointmentDto>(HttpMethod.Put, $"api/appointments/{id}/complete", null, ct);
        TempData["Success"] = "تم إنهاء الكشف.";
        return RedirectToAction(nameof(Index), new { date = date.ToString("yyyy-MM-dd"), branchId });
    }
}
