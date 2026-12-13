using App.Application.Common.Messaging;
using App.Application.Common.Notifications;

namespace App.Application.Features.Notifications.Commands;

/// "Does my phone get push messages?" Every channel the user can receive, in one call.
public sealed record SendTestNotificationCommand(Guid UserId) : IRequest<Unit>;

internal sealed class SendTestNotificationHandler(INotifier notifier)
    : IRequestHandler<SendTestNotificationCommand, Unit>
{
    public async Task<Unit> Handle(SendTestNotificationCommand request, CancellationToken ct)
    {
        await notifier.NotifyAsync(
            new(request.UserId, "notification.test", "Test notification", "If you can read this, delivery works."), ct);
        return Unit.Value;
    }
}