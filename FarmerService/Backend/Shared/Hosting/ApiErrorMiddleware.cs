using AgriConnect.Contracts.DTOs;
using Microsoft.EntityFrameworkCore;

namespace AgriConnect.Hosting;

// Give all four APIs the same readable errors. Never send a database error to the browser.
public class ApiErrorMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ApiErrorMiddleware> _logger;

    public ApiErrorMiddleware(RequestDelegate next, ILogger<ApiErrorMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        context.Response.Headers["X-Content-Type-Options"] = "nosniff";
        context.Response.Headers.CacheControl = "no-store";
        try
        {
            await _next(context);
        }
        catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested)
        {
            // The browser left the page. There is no client to receive an error response.
        }
        catch (Exception ex) when (!context.Response.HasStarted)
        {
            var (status, message) = ex switch
            {
                Problem p => (p.Status, p.Message),
                BadHttpRequestException e => (e.StatusCode, "Invalid request."),
                DbUpdateConcurrencyException => (409, "The record changed. Refresh and try again."),
                DbUpdateException => (
                    409,
                    "This change conflicts with an existing record. Refresh and check."
                ),
                HttpRequestException or TaskCanceledException => (
                    503,
                    "A required service is unavailable. Start all four services and retry."
                ),
                _ => (500, "The operation failed. Check the service log."),
            };
            if (status >= 500)
                _logger.LogError(ex, "Request failed: {Path}", context.Request.Path);
            context.Response.StatusCode = status;
            await context.Response.WriteAsJsonAsync(new ErrorResponseDto { Message = message });
        }
    }
}
