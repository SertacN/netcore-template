using App.Application.Common.Abstractions;
using Microsoft.AspNetCore.SignalR;

namespace App.API.Realtime;

/// Application's IRealtimeNotifier, implemented with SignalR. Lives in the API
/// because the hub does. Application never learns that SignalR exists.
internal sealed class SignalRNotifier(IHubContext<AppHub> hub) : IRealtimeNotifier
{
    public Task SendToUserAsync(Guid userId, string eventName, object data, CancellationToken ct = default) =>
        hub.Clients.User(userId.ToString()).SendAsync(eventName, data, ct);
}