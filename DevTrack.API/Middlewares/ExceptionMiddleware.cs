using DevTrack.Application.Services;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace DevTrack.API.Middlewares;

public sealed class ExceptionMiddleware(RequestDelegate next, ILogger<ExceptionMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        try { await next(context); }
        catch (Exception ex) when (!context.Response.HasStarted)
        {
            var (status, message) = ex switch
            {
                RequestError error => (error.Status, error.Message),
                DbUpdateException { InnerException: SqlException { Number: 2601 or 2627 } }
                    => (409, "Duplicate record."),
                DbUpdateException { InnerException: SqlException { Number: 547 } }
                    => (409, "Related data prevents this change."),
                DbUpdateConcurrencyException => (409, "Record changed. Reload and retry."),
                TimeoutException or SqlException => (503, "Database unavailable."),
                _ => (500, "Unable to complete request.")
            };
            if (status >= 500) logger.LogError(ex, "Failure on {Path}", context.Request.Path);
            context.Response.StatusCode = status;
            await context.Response.WriteAsJsonAsync(new { error = message });
        }
    }
}
