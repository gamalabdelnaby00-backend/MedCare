using System.Text.Json;
using Microsoft.EntityFrameworkCore;

namespace MedCare.API.Middleware;

public sealed class GlobalExceptionMiddleware(
    RequestDelegate next,
    ILogger<GlobalExceptionMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested)
        {
            // The client disconnected; there is no response to write.
        }
        catch (Exception exception)
        {
            if (context.Response.HasStarted)
                throw;

            var (statusCode, message) = MapException(exception);
            if (statusCode >= StatusCodes.Status500InternalServerError)
                logger.LogError(exception, "Unhandled API exception for {Method} {Path}.", context.Request.Method, context.Request.Path);
            else
                logger.LogWarning(exception, "API request rejected for {Method} {Path} with status {StatusCode}.", context.Request.Method, context.Request.Path, statusCode);

            context.Response.Clear();
            context.Response.StatusCode = statusCode;
            context.Response.ContentType = "application/problem+json";
            await context.Response.WriteAsJsonAsync(new
            {
                type = "about:blank",
                title = statusCode >= 500 ? "An unexpected server error occurred." : message,
                status = statusCode,
                detail = statusCode >= 500 ? "The request could not be completed. Contact the system administrator if the problem persists." : message,
                traceId = context.TraceIdentifier
            });
        }
    }

    private static (int StatusCode, string Message) MapException(Exception exception) => exception switch
    {
        UnauthorizedAccessException => (StatusCodes.Status403Forbidden, "You do not have access to this resource or branch."),
        KeyNotFoundException => (StatusCodes.Status404NotFound, exception.Message),
        ArgumentException => (StatusCodes.Status400BadRequest, exception.Message),
        JsonException => (StatusCodes.Status400BadRequest, "The request payload is invalid."),
        DbUpdateConcurrencyException => (StatusCodes.Status409Conflict, "The record was changed by another request. Refresh and try again."),
        InvalidOperationException => (StatusCodes.Status409Conflict, exception.Message),
        DbUpdateException => (StatusCodes.Status409Conflict, "The database rejected the requested change. Check the record constraints and try again."),
        _ => (StatusCodes.Status500InternalServerError, "An unexpected server error occurred.")
    };
}
