using MedCare.MVC.Models;
using MedCare.MVC.Services;
using Microsoft.AspNetCore.Mvc;

namespace MedCare.MVC.Controllers;

public sealed class PatientsController(MedCareApiClient client) : MedCareController(client)
{
    public async Task<IActionResult> Index(CancellationToken ct)
        => View(await Api.GetOrThrowAsync<List<PatientDto>>("api/patients", ct) ?? []);

    public async Task<IActionResult> Details(Guid id, CancellationToken ct)
    {
        var patient = await Api.GetOrThrowAsync<PatientDetailsDto>($"api/patients/{id}", ct);
        if (patient is null) return NotFound();
        var model = new PatientPageModel
        {
            Patient = patient,
            Record = await TryGetAsync<MedicalRecordDto>($"api/medicalrecords/patient/{id}", ct),
            Appointments = (await TryGetAsync<List<AppointmentDto>>($"api/appointments/patient/{id}", ct) ?? []).OrderByDescending(x => x.StartAt).ToList(),
            Invoices = await TryGetAsync<List<InvoiceDto>>($"api/payments/patients/{id}/invoices", ct) ?? [],
            FollowUps = await TryGetAsync<List<FollowUpItemDto>>($"api/followups/patient/{id}", ct) ?? []
        };
        ViewBag.CanViewRecord = Request.HttpContext.Session.Can("MedicalRecords.View");
        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Create(CancellationToken ct)
    {
        await FillBranches(ct);
        return View(new SavePatientRequest());
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(SavePatientRequest model, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(model.FullName) || string.IsNullOrWhiteSpace(model.PhoneNumber))
            ModelState.AddModelError(string.Empty, "الاسم ورقم الهاتف مطلوبان.");
        if (ModelState.ErrorCount == 0)
        {
            try
            {
                var created = await Api.SendAsync<PatientDetailsDto>(HttpMethod.Post, "api/patients", model, ct);
                TempData["Success"] = "تم تسجيل المريض بنجاح.";
                return created is null ? RedirectToAction(nameof(Index)) : RedirectToAction(nameof(Details), new { id = created.Id });
            }
            catch (ApiRequestException ex) { ModelState.AddModelError(string.Empty, ex.Message); }
        }
        await FillBranches(ct);
        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Edit(Guid id, CancellationToken ct)
    {
        var p = await Api.GetOrThrowAsync<PatientDetailsDto>($"api/patients/{id}", ct);
        if (p is null) return NotFound();
        ViewBag.PatientId = id; ViewBag.PatientNumber = p.PatientNumber;
        return View(new SavePatientRequest { FullName = p.FullName, PhoneNumber = p.PhoneNumber, Email = p.Email, DateOfBirth = p.DateOfBirth, Gender = p.Gender, Address = p.Address, Notes = p.Notes });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(Guid id, SavePatientRequest model, CancellationToken ct)
    {
        try
        {
            await Api.SendAsync<PatientDetailsDto>(HttpMethod.Put, $"api/patients/{id}", new { model.FullName, model.PhoneNumber, model.Email, model.DateOfBirth, model.Gender, model.Address, model.Notes }, ct);
            return Done("تم حفظ بيانات المريض.", nameof(Details), new { id });
        }
        catch (ApiRequestException ex) { ModelState.AddModelError(string.Empty, ex.Message); }
        ViewBag.PatientId = id;
        return View(model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SetStatus(Guid id, bool isActive, CancellationToken ct)
    {
        await Api.SendNoContentAsync(HttpMethod.Patch, $"api/patients/{id}/status?isActive={isActive.ToString().ToLowerInvariant()}", null, ct);
        return Done(isActive ? "تم تفعيل ملف المريض." : "تم إيقاف ملف المريض.", nameof(Details), new { id });
    }

    // ---------- Medical record ----------
    [HttpGet]
    public async Task<IActionResult> Record(Guid id, CancellationToken ct)
    {
        var r = await Api.GetOrThrowAsync<MedicalRecordDto>($"api/medicalrecords/patient/{id}", ct);
        var p = await Api.GetOrThrowAsync<PatientDetailsDto>($"api/patients/{id}", ct);
        ViewBag.PatientName = p?.FullName ?? "";
        return View(new UpdateMedicalRecordRequest { PatientId = id, BloodType = r?.BloodType, Allergies = r?.Allergies, ChronicDiseases = r?.ChronicDiseases, MedicalHistory = r?.MedicalHistory, FamilyMedicalHistory = r?.FamilyMedicalHistory });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Record(UpdateMedicalRecordRequest model, CancellationToken ct)
    {
        try
        {
            await Api.SendAsync<MedicalRecordDto>(HttpMethod.Put, $"api/medicalrecords/patient/{model.PatientId}", new { model.BloodType, model.Allergies, model.ChronicDiseases, model.MedicalHistory, model.FamilyMedicalHistory }, ct);
            return Done("تم حفظ السجل الطبي.", nameof(Details), new { id = model.PatientId });
        }
        catch (ApiRequestException ex) { ModelState.AddModelError(string.Empty, ex.Message); }
        ViewBag.PatientName = "";
        return View(model);
    }

    // ---------- Visits ----------
    [HttpGet]
    public async Task<IActionResult> NewVisit(Guid id, Guid? appointmentId, CancellationToken ct)
    {
        await FillVisitLookups(id, ct);
        return View(new CreateVisitForm { PatientId = id, AppointmentId = appointmentId ?? Guid.Empty });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> NewVisit(CreateVisitForm m, CancellationToken ct)
    {
        if (m.AppointmentId == Guid.Empty) ModelState.AddModelError(string.Empty, "اختر الحجز المرتبط بالزيارة.");
        if (ModelState.ErrorCount == 0)
        {
            var hasVitals = m.Temperature.HasValue || m.BloodPressureSystolic.HasValue || m.BloodPressureDiastolic.HasValue || m.HeartRate.HasValue || m.RespiratoryRate.HasValue || m.OxygenSaturation.HasValue || m.Weight.HasValue || m.Height.HasValue;
            object? vitals = hasVitals ? new { m.Temperature, m.BloodPressureSystolic, m.BloodPressureDiastolic, m.HeartRate, m.RespiratoryRate, m.OxygenSaturation, m.Weight, m.Height } : null;
            var diagnoses = new List<object>();
            if (!string.IsNullOrWhiteSpace(m.DiagnosisName)) diagnoses.Add(new { Name = m.DiagnosisName, Code = m.DiagnosisCode, Description = (string?)null, IsPrimary = true });
            var body = new { m.AppointmentId, m.ChiefComplaint, m.Symptoms, m.ExaminationNotes, m.TreatmentPlan, m.FollowUpNotes, VitalSigns = vitals, Diagnoses = diagnoses };
            try
            {
                var visit = await Api.SendAsync<MedicalVisitDto>(HttpMethod.Post, $"api/medicalrecords/patient/{m.PatientId}/visits", body, ct);
                TempData["Success"] = "تم تسجيل الزيارة الطبية.";
                return visit is null ? RedirectToAction(nameof(Details), new { id = m.PatientId }) : RedirectToAction(nameof(Visit), new { id = visit.Id, patientId = m.PatientId });
            }
            catch (ApiRequestException ex) { ModelState.AddModelError(string.Empty, ex.Message); }
        }
        await FillVisitLookups(m.PatientId, ct);
        return View(m);
    }

    public async Task<IActionResult> Visit(Guid id, Guid patientId, CancellationToken ct)
    {
        var visit = await Api.GetOrThrowAsync<MedicalVisitDto>($"api/medicalrecords/visits/{id}", ct);
        if (visit is null) return NotFound();
        var patient = await TryGetAsync<PatientDetailsDto>($"api/patients/{patientId}", ct);
        return View(new VisitPageModel
        {
            PatientId = patientId,
            PatientName = patient?.FullName ?? "",
            Visit = visit,
            Prescriptions = await TryGetAsync<List<PrescriptionDto>>($"api/prescriptions/visit/{id}", ct) ?? [],
            LabOrders = await TryGetAsync<List<LabOrderDto>>($"api/laborders/visit/{id}", ct) ?? [],
            Attachments = await TryGetAsync<List<AttachmentDto>>($"api/medicalattachments/visit/{id}", ct) ?? [],
            FollowUps = (await TryGetAsync<List<FollowUpItemDto>>($"api/followups/patient/{patientId}", ct) ?? []).Where(x => x.MedicalVisitId == id).ToList()
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> AddPrescription(PrescriptionForm m, CancellationToken ct)
    {
        var body = new { m.MedicalVisitId, m.Notes, Items = new[] { new { m.MedicationName, m.ActiveIngredient, m.Dosage, m.Frequency, m.Duration, m.Instructions } } };
        await Api.SendAsync<PrescriptionDto>(HttpMethod.Post, "api/prescriptions", body, ct);
        return Done("تمت إضافة الروشتة.", nameof(Visit), new { id = m.MedicalVisitId, patientId = m.PatientId });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> AddLabOrder(LabOrderForm m, CancellationToken ct)
    {
        await Api.SendAsync<LabOrderDto>(HttpMethod.Post, "api/laborders", new { m.MedicalVisitId, m.TestName, m.TestCode, m.Instructions }, ct);
        return Done("تم طلب التحليل.", nameof(Visit), new { id = m.MedicalVisitId, patientId = m.PatientId });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> AddLabResult(LabResultForm m, CancellationToken ct)
    {
        await Api.SendAsync<LabOrderDto>(HttpMethod.Post, $"api/laborders/{m.LabOrderId}/results", new { m.ResultValue, m.Unit, m.ReferenceRange, m.Notes }, ct);
        return Done("تم تسجيل نتيجة التحليل.", nameof(Visit), new { id = m.MedicalVisitId, patientId = m.PatientId });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> LabStatus(Guid labOrderId, int status, Guid visitId, Guid patientId, CancellationToken ct)
    {
        await Api.SendAsync<LabOrderDto>(HttpMethod.Patch, $"api/laborders/{labOrderId}/status", new { Status = status }, ct);
        return Done("تم تحديث حالة التحليل.", nameof(Visit), new { id = visitId, patientId });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Upload(Guid visitId, Guid patientId, IFormFile? file, string? description, CancellationToken ct)
    {
        if (file is null || file.Length == 0) { TempData["Error"] = "اختر ملفاً للرفع."; return RedirectToAction(nameof(Visit), new { id = visitId, patientId }); }
        await Api.UploadFileAsync($"api/medicalattachments/visit/{visitId}", file, description, ct);
        return Done("تم رفع المرفق.", nameof(Visit), new { id = visitId, patientId });
    }

    public async Task<IActionResult> Download(Guid id, string? name, CancellationToken ct)
    {
        var file = await Api.DownloadAsync($"api/medicalattachments/{id}/download", ct);
        if (file is null) return NotFound();
        return File(file.Value.Bytes, file.Value.ContentType, string.IsNullOrWhiteSpace(name) ? "attachment" : name);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteAttachment(Guid id, Guid visitId, Guid patientId, CancellationToken ct)
    {
        await Api.SendNoContentAsync(HttpMethod.Delete, $"api/medicalattachments/{id}", null, ct);
        return Done("تم حذف المرفق.", nameof(Visit), new { id = visitId, patientId });
    }

    private async Task FillBranches(CancellationToken ct)
        => ViewBag.Branches = (await LoadBranchesAsync(null, ct)).Branches;

    private async Task FillVisitLookups(Guid patientId, CancellationToken ct)
    {
        var p = await TryGetAsync<PatientDetailsDto>($"api/patients/{patientId}", ct);
        ViewBag.PatientName = p?.FullName ?? "";
        var apps = await TryGetAsync<List<AppointmentDto>>($"api/appointments/patient/{patientId}", ct) ?? [];
        ViewBag.Appointments = apps.Where(x => x.Status is 3 or 4).OrderByDescending(x => x.StartAt).ToList();
    }
}
