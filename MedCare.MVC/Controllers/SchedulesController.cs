using MedCare.MVC.Models;
using MedCare.MVC.Services;
using Microsoft.AspNetCore.Mvc;

namespace MedCare.MVC.Controllers;

public sealed class SchedulesController(MedCareApiClient client) : MedCareController(client)
{
    public async Task<IActionResult> Index(Guid? branchId, CancellationToken ct)
    {
        var (branches, selected) = await LoadBranchesAsync(branchId, ct);
        var days = selected == Guid.Empty ? new List<ScheduleDayDto>() : await Api.GetOrThrowAsync<List<ScheduleDayDto>>($"api/scheduledays/branch/{selected}", ct) ?? [];
        var breaks = new Dictionary<Guid, List<ScheduleBreakDto>>();
        foreach (var d in days) breaks[d.Id] = await TryGetAsync<List<ScheduleBreakDto>>($"api/schedulebreaks/schedule-day/{d.Id}", ct) ?? [];
        var doctors = selected == Guid.Empty ? new List<DoctorFullDto>() : await TryGetAsync<List<DoctorFullDto>>($"api/doctors/branch/{selected}", ct) ?? [];
        var from = DateOnly.FromDateTime(DateTime.Today); var to = from.AddDays(60);
        var exceptions = new List<(DoctorFullDto Doctor, ScheduleExceptionDto Item)>();
        foreach (var doc in doctors)
            foreach (var e in await TryGetAsync<List<ScheduleExceptionDto>>($"api/scheduleexceptions?doctorId={doc.Id}&branchId={selected}&fromDate={from:yyyy-MM-dd}&toDate={to:yyyy-MM-dd}", ct) ?? [])
                exceptions.Add((doc, e));
        ViewBag.Branches = branches; ViewBag.SelectedBranch = selected; ViewBag.Doctors = doctors; ViewBag.Breaks = breaks; ViewBag.Exceptions = exceptions;
        return View(days.OrderBy(x => x.DoctorName).ThenBy(x => x.DayOfWeek).ToList());
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateDay(CreateScheduleDayRequest m, CancellationToken ct)
    {
        await Api.SendAsync<ScheduleDayDto>(HttpMethod.Post, "api/scheduledays", new { m.DoctorId, m.BranchId, m.DayOfWeek, m.StartTime, m.EndTime, m.SlotDurationMinutes }, ct);
        return Done("تمت إضافة يوم العمل.", nameof(Index), new { branchId = m.BranchId });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateBreak(CreateScheduleBreakRequest m, CancellationToken ct)
    {
        await Api.SendAsync<ScheduleBreakDto>(HttpMethod.Post, "api/schedulebreaks", new { m.ScheduleDayId, m.StartTime, m.EndTime, m.Reason }, ct);
        return Done("تمت إضافة الاستراحة.", nameof(Index), new { branchId = m.BranchId });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateException(CreateScheduleExceptionRequest m, CancellationToken ct)
    {
        var holiday = m.Type == 1;
        await Api.SendAsync<ScheduleExceptionDto>(HttpMethod.Post, "api/scheduleexceptions", new { m.DoctorId, m.BranchId, m.ExceptionDate, m.Type, StartTime = holiday ? null : m.StartTime, EndTime = holiday ? null : m.EndTime, SlotDurationMinutes = holiday ? null : m.SlotDurationMinutes, m.Reason }, ct);
        return Done("تم تسجيل الاستثناء.", nameof(Index), new { branchId = m.BranchId });
    }
}
