using ParcelTrackingAPI.Domain.Exceptions;

namespace ParcelTrackingAPI.API.Middleware;

public class ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Unhandled exception: {Message}", ex.Message);
            await HandleExceptionAsync(context, ex);
        }
    }

    private static async Task HandleExceptionAsync(HttpContext context, Exception exception)
    {
        context.Response.ContentType = "application/problem+json";

        var (status, title, detail) = exception switch
        {
            InvalidStatusTransitionException e =>
                (StatusCodes.Status422UnprocessableEntity,
                 "Invalid Status Transition",
                 e.Message),

            TerminalStatusException e =>
                (StatusCodes.Status422UnprocessableEntity,
                 "Terminal Status",
                 e.Message),

            DomainException e =>
                (StatusCodes.Status400BadRequest,
                 "Domain Error",
                 e.Message),

            ArgumentException e =>
                (StatusCodes.Status400BadRequest,
                 "Bad Request",
                 e.Message),

            _ =>
                (StatusCodes.Status500InternalServerError,
                 "Internal Server Error",
                 "An unexpected error occurred.")
        };

        context.Response.StatusCode = status;

        await context.Response.WriteAsJsonAsync(new
        {
            type = $"https://httpstatuses.com/{status}",
            title,
            status,
            detail,
            instance = context.Request.Path.Value
        });
    }
}
