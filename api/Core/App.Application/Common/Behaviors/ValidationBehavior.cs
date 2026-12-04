using App.Application.Common.Exceptions;
using App.Application.Common.Messaging;
using FluentValidation;
using FluentValidation.Results;

namespace App.Application.Common.Behaviors;

/// Runs every FluentValidation validator of the request before its handler.
/// A handler therefore never sees an invalid request.
public sealed class ValidationBehavior<TRequest, TResponse>(IEnumerable<IValidator<TRequest>> validators)
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : IRequest<TResponse>
{
    public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken ct)
    {
        if (!validators.Any())
            return await next();

        var context = new ValidationContext<TRequest>(request);
        var results = await Task.WhenAll(validators.Select(v => v.ValidateAsync(context, ct)));

        var errors = results
            .SelectMany(r => r.Errors)
            .GroupBy(e => e.PropertyName)
            .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).Distinct().ToArray());

        if (errors.Count > 0)
            throw new ValidationFailedException(errors);

        return await next();
    }
}