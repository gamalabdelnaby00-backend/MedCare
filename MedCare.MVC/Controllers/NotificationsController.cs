using MedCare.MVC.Models;
using MedCare.MVC.Services;
using Microsoft.AspNetCore.Mvc;

namespace MedCare.MVC.Controllers;

public sealed class NotificationsController(MedCareApiClient client) : MedCareController(client)
{
    public async Task<IActionResult> Index(int page = 1, CancellationToken ct = default)
    {
        page = Math.Max(1, page);
        ViewBag.Page = page;
        ViewBag.CanSend = Request.HttpContext.Session.Can("Notifications.Manage");
        if (ViewBag.CanSend == true)
            ViewBag.Roles = await TryGetAsync<List<RoleDto>>("api/administration/roles", ct) ?? [];
        return View(await Api.GetOrThrowAsync<List<NotificationDto>>($"api/notifications?page={page}&pageSize=20", ct) ?? []);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> MarkRead(Guid id, CancellationToken ct)
    {
        await Api.SendNoContentAsync(HttpMethod.Put, $"api/notifications/{id}/read", null, ct);
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ReadAll(CancellationToken ct)
    {
        await Api.SendNoContentAsync(HttpMethod.Put, "api/notifications/read-all", null, ct);
        return Done("تم تعليم كل الإشعارات كمقروءة.", nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Send(SendNotificationForm m, CancellationToken ct)
    {
        object body = m.Target == "user" && m.UserId.HasValue
            ? new { UserId = m.UserId, m.Title, m.Message, m.Type }
            : new { RoleCode = m.RoleCode, m.Title, m.Message, m.Type };
        await Api.SendNoContentAsync(HttpMethod.Post, "api/notifications/send", body, ct);
        return Done("تم إرسال الإشعار.", nameof(Index));
    }
}
