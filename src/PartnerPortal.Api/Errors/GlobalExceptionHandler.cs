using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using PartnerPortal.Application.Errors;

namespace PartnerPortal.Api.Errors;

public sealed class GlobalExceptionHandler(
    ILogger<GlobalExceptionHandler> logger,
    IProblemDetailsService problemDetails) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext context, Exception exception, CancellationToken cancellationToken)
    {
        var status = exception switch
        {
            PortalNotFoundException => StatusCodes.Status404NotFound,
            PortalConflictException => StatusCodes.Status409Conflict,
            PortalForbiddenException => StatusCodes.Status403Forbidden,
            PortalUnavailableException => StatusCodes.Status503ServiceUnavailable,
            _ => StatusCodes.Status500InternalServerError
        };
        if (status == StatusCodes.Status500InternalServerError)
            logger.LogError(exception, "Unhandled exception for {Method} {Path}; trace {TraceId}",
                context.Request.Method, context.Request.Path, context.TraceIdentifier);
        else
            logger.LogWarning("Request rejected with {Status} for {Method} {Path}; trace {TraceId}",
                status, context.Request.Method, context.Request.Path, context.TraceIdentifier);
        context.Response.StatusCode = status;
        return await problemDetails.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = context,
            ProblemDetails = new ProblemDetails
            {
                Status = status,
                Title = status == StatusCodes.Status500InternalServerError ? "An unexpected error occurred." : exception.Message,
                Extensions = { ["traceId"] = context.TraceIdentifier }
            }
        });
    }
}
