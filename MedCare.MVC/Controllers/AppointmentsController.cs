using MedCare.MVC.Models;
using MedCare.MVC.Services;
using Microsoft.AspNetCore.Mvc;
namespace MedCare.MVC.Controllers;
public sealed class AppointmentsController(MedCareApiClient api) : Controller
{
    public async Task<IActionResult> Index(Guid? branchId, DateTime? date, CancellationToken ct)
    {
        if (!SignedIn()) return RedirectToAction("Login", "Account");
        try
        {
            var clinics = await api.GetAsync<List<ClinicDto>>("api/clinics", ct) ?? [];
            var clinicId = clinics.FirstOrDefault()?.Id ?? Guid.Empty;
            var branches = clinicId == Guid.Empty ? [] : await api.GetAsync<List<BranchDto>>($"api/branches/clinic/{clinicId}", ct) ?? [];
            var branch = branchId ?? branches.FirstOrDefault(x => x.IsActive)?.Id ?? Guid.Empty;
            var selectedDate = date ?? DateTime.Today;
            var rows = branch == Guid.Empty ? [] : await api.GetAsync<List<AppointmentDto>>($"api/appointments/branch/{branch}?date={selectedDate:yyyy-MM-dd}", ct) ?? [];
            var patients = await api.GetAsync<List<PatientDto>>("api/patients", ct) ?? [];
            var patientMap = patients.ToDictionary(x => x.Id, x => x);
            ViewBag.Branches = branches; ViewBag.SelectedBranch = branch; ViewBag.SelectedDate = selectedDate;
            ViewBag.Patients = patientMap;
            return View(rows.OrderBy(x => x.StartAt).ToList());
        }
        catch (ApiUnauthorizedException) { HttpContext.Session.Clear(); return RedirectToAction("Login", "Account"); }
        catch (ApiRequestException ex) { ViewBag.Error = ex.Message; return View(new List<AppointmentDto>()); }
        catch (HttpRequestException) { ViewBag.Error = "تعذر الاتصال بالـ API."; return View(new List<AppointmentDto>()); }
    }
    [HttpGet] public async Task<IActionResult> Create(Guid? branchId, Guid? patientId, Guid? doctorId, CancellationToken ct)
    {
        if (!SignedIn()) return RedirectToAction("Login", "Account");
        var clinics = await api.GetAsync<List<ClinicDto>>("api/clinics", ct) ?? [];
        var clinicId = clinics.FirstOrDefault()?.Id ?? Guid.Empty;
        var branches = clinicId == Guid.Empty ? [] : await api.GetAsync<List<BranchDto>>($"api/branches/clinic/{clinicId}", ct) ?? [];
        var branch = branchId ?? branches.FirstOrDefault(x => x.IsActive)?.Id ?? Guid.Empty;
        ViewBag.Branches = branches; ViewBag.SelectedBranch = branch;
        ViewBag.Doctors = branch == Guid.Empty ? [] : await api.GetAsync<List<DoctorDto>>($"api/doctors/branch/{branch}", ct) ?? [];
        ViewBag.Services = branch == Guid.Empty ? [] : await api.GetAsync<List<BranchServiceDto>>($"api/branchservices/branch/{branch}", ct) ?? [];
        ViewBag.Patients = await api.GetAsync<List<PatientDto>>("api/patients", ct) ?? [];
        return View(new CreateAppointmentRequest { BranchId = branch, PatientId = patientId ?? Guid.Empty, DoctorId = doctorId ?? Guid.Empty, StartAt = DateTime.Today.AddHours(9), Source = 2 });
    }
    [HttpPost, ValidateAntiForgeryToken] public async Task<IActionResult> Create(CreateAppointmentRequest model, CancellationToken ct)
    {
        if (!SignedIn()) return RedirectToAction("Login", "Account");
        try { await api.SendAsync<AppointmentDto>(HttpMethod.Post, "api/appointments", model, ct); TempData["Success"] = "تم تسجيل الحجز بنجاح."; return RedirectToAction(nameof(Index), new { branchId = model.BranchId, date = model.StartAt.Date }); }
        catch (ApiRequestException ex) { ModelState.AddModelError(string.Empty, ex.Message); }
        var clinics = await api.GetAsync<List<ClinicDto>>("api/clinics", ct) ?? [];
        var clinicId = clinics.FirstOrDefault()?.Id ?? Guid.Empty;
        ViewBag.Branches = clinicId == Guid.Empty ? [] : await api.GetAsync<List<BranchDto>>($"api/branches/clinic/{clinicId}", ct) ?? [];
        ViewBag.SelectedBranch = model.BranchId;
        ViewBag.Doctors = await api.GetAsync<List<DoctorDto>>($"api/doctors/branch/{model.BranchId}", ct) ?? [];
        ViewBag.Services = await api.GetAsync<List<BranchServiceDto>>($"api/branchservices/branch/{model.BranchId}", ct) ?? [];
        ViewBag.Patients = await api.GetAsync<List<PatientDto>>("api/patients", ct) ?? [];
        return View(model);
    }
    [HttpPost, ValidateAntiForgeryToken] public async Task<IActionResult> Action(Guid id, string operation, string? reason, Guid branchId, DateTime date, CancellationToken ct)
    {
        if (!SignedIn()) return RedirectToAction("Login", "Account");
        var routes = new Dictionary<string, (string path, object? body)> {
            ["confirm"] = ($"api/appointments/{id}/confirm", null), ["check-in"] = ($"api/appointments/{id}/check-in", null),
            ["complete"] = ($"api/appointments/{id}/complete", null), ["cancel"] = ($"api/appointments/{id}/cancel", new CancelAppointmentRequest { CancellationReason = reason }),
            ["reject"] = ($"api/appointments/{id}/reject", string.IsNullOrWhiteSpace(reason) ? null : new RejectRequest { Reason = reason }), ["no-show"] = ($"api/appointments/{id}/no-show", null),
            ["start"] = ($"api/appointments/{id}/start", null)
        };
        if (routes.TryGetValue(operation, out var route)) { try { await api.SendAsync<AppointmentDto>(HttpMethod.Put, route.path, route.body, ct); TempData["Success"] = "تم تحديث حالة الحجز."; } catch (ApiRequestException ex) { TempData["Error"] = ex.Message; } }
        return RedirectToAction(nameof(Index), new { branchId, date });
    }
    // ---------- Reason form (cancel / reject) ----------
    [HttpGet] public async Task<IActionResult> Reason(Guid id, string operation, Guid branchId, DateTime date, CancellationToken ct)
    {
        if (!SignedIn()) return RedirectToAction("Login", "Account");
        if (operation is not ("cancel" or "reject")) return NotFound();
        try
        {
            var model = await LoadAsync(id, ct);
            if (model is null) return NotFound();
            ViewBag.Operation = operation; ViewBag.BranchId = branchId; ViewBag.Date = date; ViewBag.PatientName = model.Value.Patient;
            return View(model.Value.Appointment);
        }
        catch (ApiUnauthorizedException) { HttpContext.Session.Clear(); return RedirectToAction("Login", "Account"); }
        catch (ApiRequestException ex) { TempData["Error"] = ex.Message; return RedirectToAction(nameof(Index), new { branchId, date }); }
    }

    // ---------- Reschedule ----------
    [HttpGet] public async Task<IActionResult> Reschedule(Guid id, Guid branchId, DateTime date, CancellationToken ct)
    {
        if (!SignedIn()) return RedirectToAction("Login", "Account");
        try
        {
            var model = await LoadAsync(id, ct);
            if (model is null) return NotFound();
            ViewBag.BranchId = branchId; ViewBag.Date = date; ViewBag.PatientName = model.Value.Patient;
            return View(model.Value.Appointment);
        }
        catch (ApiUnauthorizedException) { HttpContext.Session.Clear(); return RedirectToAction("Login", "Account"); }
        catch (ApiRequestException ex) { TempData["Error"] = ex.Message; return RedirectToAction(nameof(Index), new { branchId, date }); }
    }

    [HttpPost, ValidateAntiForgeryToken] public async Task<IActionResult> Reschedule(Guid id, DateTime newStartAt, string? reason, Guid branchId, DateTime date, CancellationToken ct)
    {
        if (!SignedIn()) return RedirectToAction("Login", "Account");
        try
        {
            await api.SendAsync<AppointmentDto>(HttpMethod.Put, $"api/appointments/{id}/reschedule", new RescheduleRequest { NewStartAt = newStartAt, Reason = reason ?? "" }, ct);
            TempData["Success"] = "تمت إعادة جدولة الحجز.";
            return RedirectToAction(nameof(Index), new { branchId, date = newStartAt.Date });
        }
        catch (ApiRequestException ex) { TempData["Error"] = ex.Message; }
        catch (ApiUnauthorizedException) { HttpContext.Session.Clear(); return RedirectToAction("Login", "Account"); }
        return RedirectToAction(nameof(Reschedule), new { id, branchId, date });
    }

    // ---------- History ----------
    public async Task<IActionResult> History(Guid id, Guid branchId, DateTime date, CancellationToken ct)
    {
        if (!SignedIn()) return RedirectToAction("Login", "Account");
        try
        {
            var model = await LoadAsync(id, ct);
            if (model is null) return NotFound();
            ViewBag.BranchId = branchId; ViewBag.Date = date; ViewBag.PatientName = model.Value.Patient;
            ViewBag.Appointment = model.Value.Appointment;
            return View(await api.GetOrThrowAsync<List<AppointmentHistoryDto>>($"api/appointments/{id}/history", ct) ?? []);
        }
        catch (ApiUnauthorizedException) { HttpContext.Session.Clear(); return RedirectToAction("Login", "Account"); }
        catch (ApiRequestException ex) { TempData["Error"] = ex.Message; return RedirectToAction(nameof(Index), new { branchId, date }); }
    }

    private async Task<(AppointmentDto Appointment, string Patient)?> LoadAsync(Guid id, CancellationToken ct)
    {
        var appointment = await api.GetOrThrowAsync<AppointmentDto>($"api/appointments/{id}", ct);
        if (appointment is null) return null;
        var patient = await api.GetAsync<PatientDto>($"api/patients/{appointment.PatientId}", ct);
        return (appointment, patient?.FullName ?? "");
    }

    private bool SignedIn() => HttpContext.Session.GetString("AccessToken") is not null;
}
