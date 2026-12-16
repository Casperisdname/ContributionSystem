using ContributionSystem.Api.Exceptions;

namespace ContributionSystem.Api.Middleware;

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
            var (status, message) = ex switch
            {
                DuplicateMemberException => (StatusCodes.Status409Conflict, ex.Message),
                NotFoundException => (StatusCodes.Status404NotFound, ex.Message),
                BusinessRuleException => (StatusCodes.Status422UnprocessableEntity, ex.Message),
                _ => (StatusCodes.Status500InternalServerError, "An unexpected error occurred.")
            };

            if (status == StatusCodes.Status500InternalServerError)
                logger.LogError(ex, "Unhandled exception");

            context.Response.StatusCode = status;
            await context.Response.WriteAsJsonAsync(new { status, error = message });
        }
    }
}