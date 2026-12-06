using System.Security.Claims;
using MedCare.Application.Notifications.DTOs;
using MedCare.Application.Notifications.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MedCare.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public sealed class NotificationsController(INotificationService notificationService) : ControllerBase
{
    [HttpGet]
    [Authorize(Policy = "Notifications.View")]
    public async Task<ActionResult<IReadOnlyList<NotificationDto>>> GetMine([FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken cancellationToken = default)
        => Ok(await notificationService.GetMyNotificationsAsync(CurrentUserId(), page, pageSize, cancellationToken));

    [HttpGet("unread-count")]
    [Authorize(Policy = "Notifications.View")]
    public async Task<ActionResult<int>> GetUnreadCount(CancellationToken cancellationToken)
        => Ok(await notificationService.GetUnreadCountAsync(CurrentUserId(), cancellationToken));

    [HttpPut("{id:guid}/read")]
    [Authorize(Policy = "Notifications.View")]
    public async Task<IActionResult> MarkRead(Guid id, CancellationToken cancellationToken)
        => await notificationService.MarkAsReadAsync(id, CurrentUserId(), cancellationToken) ? NoContent() : NotFound();

    [HttpPut("read-all")]
    [Authorize(Policy = "Notifications.View")]
    public async Task<ActionResult<int>> MarkAllRead(CancellationToken cancellationToken)
        => Ok(new { updatedCount = await notificationService.MarkAllAsReadAsync(CurrentUserId(), cancellationToken) });

    [HttpPost("send")]
    [Authorize(Policy = "Notifications.Manage")]
    public async Task<IActionResult> Send([FromBody] CreateNotificationDto request, CancellationToken cancellationToken)
    {
        if (request.UserId.HasValue == !string.IsNullOrWhiteSpace(request.RoleCode))
            return BadRequest(new { message = "Specify exactly one of UserId or RoleCode." });
        try
        {
            if (request.UserId.HasValue)
                await notificationService.SendToUserAsync(request.UserId.Value, request.Title, request.Message, request.Type, cancellationToken);
            else
                await notificationService.SendToRoleAsync(request.RoleCode!, request.Title, request.Message, request.Type, cancellationToken);
            return Accepted();
        }
        catch (ArgumentException ex) { return BadRequest(new { message = ex.Message }); }
    }

    private Guid CurrentUserId()
    {
        var value = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        return Guid.TryParse(value, out var id) ? id : throw new UnauthorizedAccessException("Authenticated user id claim is missing or invalid.");
    }
}
