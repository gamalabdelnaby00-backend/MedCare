using MedCare.MVC.Models;
using MedCare.MVC.Services;
using Microsoft.AspNetCore.Mvc;

namespace MedCare.MVC.Controllers;

public sealed class SpecialtiesController(MedCareApiClient client) : MedCareController(client)
{
    public async Task<IActionResult> Index(CancellationToken ct)
    {
        var clinicId = await ClinicIdAsync(ct);
        ViewBag.NoClinic = clinicId == Guid.Empty;
        ViewBag.CanManage = Request.HttpContext.Session.Can("Specialties.Manage");
        if (clinicId == Guid.Empty)
        {
            ViewBag.Departments = new List<DepartmentItemDto>();
            return View(new List<SpecialtyItemDto>());
        }

        ViewBag.Departments = await Api.GetOrThrowAsync<List<DepartmentItemDto>>($"api/departments/clinic/{clinicId}", ct) ?? [];
        return View(await Api.GetOrThrowAsync<List<SpecialtyItemDto>>($"api/specialties/clinic/{clinicId}", ct) ?? []);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SeedDefaults(CancellationToken ct)
    {
        var clinicId = await ClinicIdAsync(ct);
        var result = await Api.SendAsync<SeedDefaultsResultDto>(HttpMethod.Post, "api/specialties/defaults", new { ClinicId = clinicId }, ct);
        return Done(result is null
            ? "تمت العملية."
            : $"تمت إضافة {result.DepartmentsAdded} قسم و{result.SpecialtiesAdded} تخصص" + (result.SpecialtiesSkipped > 0 ? $" (تم تخطي {result.SpecialtiesSkipped} موجود مسبقاً)." : "."), nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateDepartment(string name, string? description, CancellationToken ct)
    {
        var clinicId = await ClinicIdAsync(ct);
        await Api.SendAsync<DepartmentItemDto>(HttpMethod.Post, "api/departments", new { ClinicId = clinicId, Name = name, Description = description }, ct);
        return Done("تمت إضافة القسم.", nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateSpecialty(Guid departmentId, string name, string? description, CancellationToken ct)
    {
        await Api.SendAsync<SpecialtyItemDto>(HttpMethod.Post, "api/specialties", new { DepartmentId = departmentId, Name = name, Description = description }, ct);
        return Done("تمت إضافة التخصص. فعّله في الفرع من شاشة الفروع ← التخصصات، أو اتركه يُفعَّل تلقائياً عند إضافة طبيب.", nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SetDepartmentStatus(Guid id, bool isActive, CancellationToken ct)
    {
        await Api.SendAsync<DepartmentItemDto>(HttpMethod.Put, $"api/departments/{id}/status", new { IsActive = isActive }, ct);
        return Done("تم تحديث حالة القسم.", nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SetStatus(Guid id, bool isActive, CancellationToken ct)
    {
        await Api.SendAsync<SpecialtyItemDto>(HttpMethod.Put, $"api/specialties/{id}/status", new { IsActive = isActive }, ct);
        return Done("تم تحديث حالة التخصص.", nameof(Index));
    }
}
