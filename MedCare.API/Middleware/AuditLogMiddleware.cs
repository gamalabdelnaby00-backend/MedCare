using System.Security.Claims;
using MedCare.Domain.AuditLogs;
using MedCare.Infrastructure.Data;

namespace MedCare.API.Middleware;

/// <summary>
/// Records successful state-changing HTTP requests without capturing request bodies,
/// credentials, tokens, or other potentially sensitive payloads.
/// </summary>
public sealed class AuditLogMiddleware(RequestDelegate next, ILogger<AuditLogMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context, MedCareDbContext dbContext)
    {
        await next(context);

        if (!ShouldAudit(context.Request.Method, context.Response.StatusCode, context.Request.Path))
            return;

        try
        {
            var userIdValue = context.User.FindFirstValue(ClaimTypes.NameIdentifier)
                              ?? context.User.FindFirstValue("sub");
            Guid? userId = Guid.TryParse(userIdValue, out var parsedUserId) ? parsedUserId : null;

            var endpoint = context.GetEndpoint();
            var actionName = endpoint?.Metadata.GetMetadata<Microsoft.AspNetCore.Mvc.Controllers.ControllerActionDescriptor>()?.ActionName
                             ?? context.Request.Method;
            var controllerName = endpoint?.Metadata.GetMetadata<Microsoft.AspNetCore.Mvc.Controllers.ControllerActionDescriptor>()?.ControllerName
                                 ?? "HttpEndpoint";

            dbContext.AuditLogs.Add(new AuditLog
            {
                UserId = userId,
                Action = $"{context.Request.Method}:{actionName}",
                EntityName = controllerName,
                EntityId = TryGetRouteGuid(context),
                Description = $"HTTP {context.Request.Method} {context.Request.Path} returned {context.Response.StatusCode}",
                IpAddress = context.Connection.RemoteIpAddress?.ToString(),
                ActionDate = DateTime.UtcNow
            });

            await dbContext.SaveChangesAsync(context.RequestAborted);
        }
        catch (Exception exception)
        {
            // Audit failures must be visible to operators but must not turn an already
            // completed business request into a failed response.
            logger.LogError(exception, "Failed to write audit log for {Method} {Path}",
                context.Request.Method, context.Request.Path);
        }
    }

    public static bool ShouldAudit(string method, int statusCode, PathString path)
    {
        if (statusCode >= StatusCodes.Status400BadRequest)
            return false;

        if (HttpMethods.IsGet(method) || HttpMethods.IsHead(method) ||
            HttpMethods.IsOptions(method) || HttpMethods.IsTrace(method))
            return false;

        return !path.StartsWithSegments("/api/AuditLogs", StringComparison.OrdinalIgnoreCase);
    }

    private static Guid? TryGetRouteGuid(HttpContext context)
    {
        foreach (var value in context.Request.RouteValues.Values)
        {
            if (value is not null && Guid.TryParse(value.ToString(), out var id))
                return id;
        }

        return null;
    }
}
