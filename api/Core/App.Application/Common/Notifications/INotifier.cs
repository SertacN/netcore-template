namespace App.Application.Common.Notifications;

public sealed record NotificationRequest(
    Guid UserId,
    string Type,
    string Title,
    string? Body = null,
    Guid? SourceId = null);

/// The one door to a user: realtime, push and e-mail behind it. In Common, not in a feature,
/// because every feature may notify and a feature cannot use another feature.
public interface INotifier
{
    /// Saves the notification and queues one delivery job per channel. Commits on its own.
    Task NotifyAsync(NotificationRequest request, CancellationToken ct);
}