namespace App.Application.Common.Abstractions;

/// Pushes an event to every open connection (tab, device) of one user.
public interface IRealtimeNotifier
{
    Task SendToUserAsync(Guid userId, string eventName, object data, CancellationToken ct = default);
}