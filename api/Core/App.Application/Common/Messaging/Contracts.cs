namespace App.Application.Common.Messaging;

/// A message with a response. Commands change state, queries only read.
public interface IRequest<TResponse>
{
}

public interface IRequestHandler<TRequest, TResponse> where TRequest : IRequest<TResponse>
{
    Task<TResponse> Handle(TRequest request, CancellationToken ct);
}

public delegate Task<TResponse> RequestHandlerDelegate<TResponse>();

/// Runs around every handler: validation today, logging or transactions tomorrow.
public interface IPipelineBehavior<TRequest, TResponse> where TRequest : IRequest<TResponse>
{
    Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken ct);
}

/// What controllers (and anything else) use to send a request to its handler.
public interface ISender
{
    Task<TResponse> Send<TResponse>(IRequest<TResponse> request, CancellationToken ct = default);
}

/// The response of a command that has nothing to return.
public readonly record struct Unit
{
    public static readonly Unit Value = new();
}