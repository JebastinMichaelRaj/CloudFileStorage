using System.Net;
using System.Text.Json;

namespace CloudFileStorage.Web.Middleware;

/// <summary>
/// Centralized error handler. Catches unhandled exceptions, logs them with
/// full detail server-side, and returns a safe, generic response to the
/// client so internal details are never leaked.
/// </summary>
public class ExceptionHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionHandlingMiddleware> _logger;

    public ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unhandled exception for {Path}", context.Request.Path);

            if (context.Response.HasStarted)
            {
                throw;
            }

            var wantsJson = context.Request.Path.StartsWithSegments("/api") ||
                             context.Request.Headers.Accept.ToString().Contains("application/json");

            context.Response.Clear();
            context.Response.StatusCode = (int)HttpStatusCode.InternalServerError;

            if (wantsJson)
            {
                context.Response.ContentType = "application/json";
                await context.Response.WriteAsync(JsonSerializer.Serialize(new
                {
                    error = "An unexpected error occurred. Please try again later."
                }));
            }
            else
            {
                context.Response.Redirect("/Home/Error");
            }
        }
    }
}
