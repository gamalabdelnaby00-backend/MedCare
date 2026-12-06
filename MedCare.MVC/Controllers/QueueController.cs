using MedCare.MVC.Models;
using MedCare.MVC.Services;
using Microsoft.AspNetCore.Mvc;

namespace MedCare.MVC.Controllers;

public sealed class QueueController(MedCareApiClient client) : MedCareController(client)
{
    private static readonly HashSet<string> Operations = ["call", "start", "complete", "skip", "requeue"];

    public async Task<IActionResult> Index(Guid? branchId, DateTime? date, CancellationToken ct)
    {
        var (branches, selected) = await LoadBranchesAsync(branchId, ct);
        var day = (date ?? DateTime.Today).Date;
        var tickets = selected == Guid.Empty
            ? new List<QueueTicketDto>()
            : await Api.GetOrThrowAsync<List<QueueTicketDto>>($"api/queues/branch/{selected}?date={day:yyyy-MM-dd}", ct) ?? [];
        ViewBag.Branches = branches; ViewBag.SelectedBranch = selected; ViewBag.Date = day;
        ViewBag.CanManage = Request.HttpContext.Session.Can("Queues.Manage");
        return View(tickets.OrderBy(x => x.QueueNumber).ToList());
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Move(Guid id, string operation, Guid branchId, DateTime date, CancellationToken ct)
    {
        if (!Operations.Contains(operation)) { TempData["Error"] = "عملية غير معروفة."; return RedirectToAction(nameof(Index), new { branchId, date = date.ToString("yyyy-MM-dd") }); }
        await Api.SendAsync<QueueTicketDto>(HttpMethod.Put, $"api/queues/{id}/{operation}", null, ct);
        return RedirectToAction(nameof(Index), new { branchId, date = date.ToString("yyyy-MM-dd") });
    }
}
