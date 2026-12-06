using MedCare.MVC.Models;
using MedCare.MVC.Services;
using Microsoft.AspNetCore.Mvc;
namespace MedCare.MVC.Controllers;
public sealed class SettingsController(MedCareApiClient api) : Controller
{
    [HttpGet] public async Task<IActionResult> Index(Guid? clinicId, CancellationToken ct)
    {
        if (HttpContext.Session.GetString("AccessToken") is null) return RedirectToAction("Login", "Account");
        var clinics = await api.GetAsync<List<ClinicDto>>("api/clinics", ct) ?? [];
        var id = clinicId ?? clinics.FirstOrDefault()?.Id ?? Guid.Empty;
        ViewBag.ClinicName = clinics.FirstOrDefault(x => x.Id == id)?.Name ?? "";
        ViewBag.ClinicId = id;
        var settings = id == Guid.Empty ? null : await api.GetAsync<ClinicSettingsDto>($"api/clinics/{id}/settings", ct);
        ViewBag.Services = new List<BranchServiceDto>();
        ViewBag.SettingsUnavailable = settings is null;
        ViewBag.FollowUpPolicy = id == Guid.Empty ? null : await api.GetAsync<FollowUpPolicyItem>($"api/clinics/{id}/follow-up-policy", ct);
        return View(settings ?? new ClinicSettingsDto { ClinicId = id });
    }
    [HttpPost, ValidateAntiForgeryToken] public async Task<IActionResult> SaveFollowUpPolicy(FollowUpPolicyItem model, CancellationToken ct)
    {
        if (HttpContext.Session.GetString("AccessToken") is null) return RedirectToAction("Login", "Account");
        try { await api.SendAsync<FollowUpPolicyItem>(HttpMethod.Put, $"api/clinics/{model.ClinicId}/follow-up-policy", new { model.IsEnabled, model.ValidityDays, model.PriceType, model.PriceValue }, ct); TempData["Success"] = "تم حفظ سياسة إعادة الكشف."; }
        catch (ApiRequestException ex) { TempData["Error"] = ex.Message; }
        return RedirectToAction(nameof(Index), new { clinicId = model.ClinicId });
    }
    [HttpPost, ValidateAntiForgeryToken] public async Task<IActionResult> Save(ClinicSettingsDto model, CancellationToken ct)
    {
        if (HttpContext.Session.GetString("AccessToken") is null) return RedirectToAction("Login", "Account");
        var body = new { model.DefaultLanguage, model.CurrencyCode, model.TimeZone, model.DefaultAppointmentDurationMinutes, model.BookingAdvanceDays, model.AllowOnlineBooking, model.RequireReceptionConfirmation };
        try { await api.SendAsync<ClinicSettingsDto>(HttpMethod.Put, $"api/clinics/{model.ClinicId}/settings", body, ct); TempData["Success"] = "تم حفظ الإعدادات."; }
        catch (ApiRequestException ex) { TempData["Error"] = ex.Message; }
        return RedirectToAction(nameof(Index), new { clinicId = model.ClinicId });
    }
}
