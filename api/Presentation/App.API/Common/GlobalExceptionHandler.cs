using App.Application.Common.Exceptions;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.WebUtilities;

namespace App.API.Common;

/// Every exception leaves the API as RFC 9457 ProblemDetails, with a stable "code".
/// A 500 never leaks its message: the reason goes to the log only.
internal sealed class GlobalExceptionHandler(
    IProblemDetailsService problemDetails,
    ILogger<GlobalExceptionHandler> logger)
    : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken ct)
    {
        // The client hung up: nothing to answer and nothing to log as an error.
        if (exception is OperationCanceledException && context.RequestAborted.IsCancellationRequested)
            return true;

        var (status, code, problem) = exception switch
        {
            ValidationFailedException v => (v.StatusCode, v.Code, new HttpValidationProblemDetails(v.Errors)),
            AppException a => (a.StatusCode, a.Code, new ProblemDetails()),
            BadHttpRequestException b => (b.StatusCode, "bad_request", new ProblemDetails()),
            _ => (StatusCodes.Status500InternalServerError, "internal_server_error", new ProblemDetails()),
        };

        if (status >= 500)
            logger.LogError(exception, "Unhandled exception on {Method} {Path}", context.Request.Method,
                context.Request.Path);
        else
            logger.LogWarning("Request failed with {Code} ({Status}) on {Method} {Path}", code, status,
                context.Request.Method, context.Request.Path);

        problem.Status = status;
        problem.Title = ReasonPhrases.GetReasonPhrase(status);
        problem.Extensions["code"] = code;
        context.Response.StatusCode = status;

        return await problemDetails.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = context,
            ProblemDetails = problem,
            Exception = exception,
        });
    }
}