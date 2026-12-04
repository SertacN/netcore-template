namespace App.Application.Common.Exceptions;

/// An expected failure. Code is a stable, machine-readable string clients switch on
/// ("reminder_not_found"), never a sentence. The API turns these into ProblemDetails.
public abstract class AppException(int statusCode, string code) : Exception(code)
{
    public int StatusCode { get; } = statusCode;
    public string Code { get; } = code;
}

public sealed class BadRequestException(string code) : AppException(400, code);

public sealed class UnauthorizedException(string code) : AppException(401, code);

public sealed class ForbiddenException(string code) : AppException(403, code);

public sealed class NotFoundException(string code) : AppException(404, code);

public sealed class ConflictException(string code) : AppException(409, code);

public sealed class ValidationFailedException(IDictionary<string, string[]> errors)
    : AppException(400, "validation_error")
{
    public IDictionary<string, string[]> Errors { get; } = errors;
}