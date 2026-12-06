using MedCare.MVC.Models;
using MedCare.MVC.Services;
using Microsoft.AspNetCore.Mvc;

namespace MedCare.MVC.Controllers;

public sealed class AuditLogsController(MedCareApiClient client) : MedCareController(client)
{
    public async Task<IActionResult> Index(DateTime? fromDate, DateTime? toDate, string? entityName, Guid? userId, int page = 1, CancellationToken ct = default)
    {
        page = Math.Max(1, page);
        var q = new List<string> { $"page={page}", "pageSize=50" };
        if (fromDate.HasValue) q.Add($"fromUtc={fromDate.Value.Date.ToUniversalTime():yyyy-MM-ddTHH:mm:ssZ}");
        if (toDate.HasValue) q.Add($"toUtc={toDate.Value.Date.AddDays(1).ToUniversalTime():yyyy-MM-ddTHH:mm:ssZ}");
        if (!string.IsNullOrWhiteSpace(entityName)) q.Add($"entityName={Uri.EscapeDataString(entityName.Trim())}");
        if (userId.HasValue) q.Add($"userId={userId}");
        ViewBag.From = fromDate; ViewBag.To = toDate; ViewBag.Entity = entityName; ViewBag.Page = page;
        return View(await Api.GetOrThrowAsync<List<AuditLogDto>>("api/audit-logs?" + string.Join('&', q), ct) ?? []);
    }
}
