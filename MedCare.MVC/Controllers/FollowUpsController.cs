using MedCare.MVC.Models;
using MedCare.MVC.Services;
using Microsoft.AspNetCore.Mvc;

namespace MedCare.MVC.Controllers;

public sealed class FollowUpsController(MedCareApiClient client) : MedCareController(client)
{
    private static readonly string[] Buckets = ["overdue", "today", "upcoming", "open", "closed", "all"];

    public async Task<IActionResult> Index(string? bucket, Guid? branchId, CancellationToken ct)
    {
        var current = Buckets.Contains(bucket) ? bucket! : "open";
        var branchPart = branchId is null || branchId == Guid.Empty ? "" : $"&branchId={branchId}";

        var items = await Api.GetOrThrowAsync<List<FollowUpItemDto>>($"api/followups?bucket={current}{branchPart}", ct) ?? [];

        // Counters for the three working tabs.
        ViewBag.Overdue = (await TryGetAsync<List<FollowUpItemDto>>($"api/followups?bucket=overdue{branchPart}", ct) ?? []).Count;
        ViewBag.Today = (await TryGetAsync<List<FollowUpItemDto>>($"api/followups?bucket=today{branchPart}", ct) ?? []).Count;
        ViewBag.Upcoming = (await TryGetAsync<List<FollowUpItemDto>>($"api/followups?bucket=upcoming{branchPart}", ct) ?? []).Count;

        ViewBag.Bucket = current; ViewBag.BranchId = branchId;
        ViewBag.Branches = (await LoadBranchesAsync(null, ct)).Branches;
        return View(items);
    }

    // The patient comes from the visit (never typed): the form is opened from the visit page.
    [HttpGet]
    public async Task<IActionResult> Create(Guid visitId, Guid patientId, CancellationToken ct)
    {
        var patient = await TryGetAsync<PatientDetailsDto>($"api/patients/{patientId}", ct);
        if (patient is null) return NotFound();

        var clinicId = await ClinicIdAsync(ct);
        var policy = clinicId == Guid.Empty ? null : await TryGetAsync<FollowUpPolicyItem>($"api/clinics/{clinicId}/follow-up-policy", ct);
        policy ??= new FollowUpPolicyItem();

        ViewBag.PatientName = patient.FullName; ViewBag.Policy = policy;
        return View(new CreateFollowUpForm { MedicalVisitId = visitId, PatientId = patientId, DueDate = DateTime.Today.AddDays(policy.ValidityDays) });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CreateFollowUpForm m, CancellationToken ct)
    {
        await Api.SendAsync<FollowUpItemDto>(HttpMethod.Post, "api/followups", new { m.MedicalVisitId, DueDate = m.DueDate.ToString("yyyy-MM-dd"), m.Notes }, ct);
        TempData["Success"] = "تم تحديد المتابعة.";
        return RedirectToAction("Visit", "Patients", new { id = m.MedicalVisitId, patientId = m.PatientId });
    }

    [HttpGet]
    public async Task<IActionResult> Complete(Guid id, CancellationToken ct)
    {
        var followUp = await Api.GetOrThrowAsync<FollowUpItemDto>($"api/followups/{id}", ct);
        if (followUp is null) return NotFound();

        // Later visits of the same patient: the one that fulfilled this follow-up can be linked.
        var record = await TryGetAsync<MedicalRecordDto>($"api/medicalrecords/patient/{followUp.PatientId}", ct);
        ViewBag.Visits = (record?.Visits ?? []).Where(x => x.VisitDate > followUp.VisitDate && x.Id != followUp.MedicalVisitId).OrderByDescending(x => x.VisitDate).ToList();
        return View(followUp);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Complete(Guid id, string? result, Guid? followUpVisitId, CancellationToken ct)
    {
        await Api.SendAsync<FollowUpItemDto>(HttpMethod.Put, $"api/followups/{id}/complete", new { Result = result ?? "", FollowUpVisitId = followUpVisitId }, ct);
        return Done("تم تسجيل نتيجة المتابعة وإغلاقها.", nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Cancel(Guid id, CancellationToken ct)
    {
        var followUp = await Api.GetOrThrowAsync<FollowUpItemDto>($"api/followups/{id}", ct);
        return followUp is null ? NotFound() : View(followUp);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(Guid id, string? reason, CancellationToken ct)
    {
        await Api.SendAsync<FollowUpItemDto>(HttpMethod.Put, $"api/followups/{id}/cancel", new { Reason = reason ?? "" }, ct);
        return Done("تم إلغاء المتابعة.", nameof(Index));
    }
}
