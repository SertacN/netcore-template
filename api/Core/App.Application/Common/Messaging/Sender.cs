using System.Collections.Concurrent;
using Microsoft.Extensions.DependencyInjection;

namespace App.Application.Common.Messaging;

public sealed class Sender(IServiceProvider services) : ISender
{
    // One wrapper per request type, built once with reflection and then reused.
    private static readonly ConcurrentDictionary<Type, object> Wrappers = new();

    public Task<TResponse> Send<TResponse>(IRequest<TResponse> request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var wrapper = (HandlerWrapper<TResponse>)Wrappers.GetOrAdd(request.GetType(), requestType =>
            Activator.CreateInstance(
                typeof(HandlerWrapper<,>).MakeGenericType(requestType, typeof(TResponse)))!);

        return wrapper.Handle(request, services, ct);
    }
}

// Send() only knows TResponse at compile time. These two classes turn the request's
// runtime type back into a generic argument, so the handler can be resolved from DI.
internal abstract class HandlerWrapper<TResponse>
{
    public abstract Task<TResponse> Handle(IRequest<TResponse> request, IServiceProvider services,
        CancellationToken ct);
}

internal sealed class HandlerWrapper<TRequest, TResponse> : HandlerWrapper<TResponse>
    where TRequest : IRequest<TResponse>
{
    public override Task<TResponse> Handle(IRequest<TResponse> request, IServiceProvider services, CancellationToken ct)
    {
        var typed = (TRequest)request;
        var handler = services.GetRequiredService<IRequestHandler<TRequest, TResponse>>();

        // The handler is the innermost step. Behaviors wrap it from the inside out,
        // so the first one registered ends up outermost and runs first.
        RequestHandlerDelegate<TResponse> next = () => handler.Handle(typed, ct);
        foreach (var behavior in services.GetServices<IPipelineBehavior<TRequest, TResponse>>().Reverse())
        {
            var inner = next;
            next = () => behavior.Handle(typed, inner, ct);
        }

        return next();
    }
}