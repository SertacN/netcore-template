using App.Application.Common.Abstractions;
using App.Application.Common.Messaging;
using App.Application.Common.Notifications;

namespace App.Application.Features.Notifications.Commands;

/// Idempotent: an unknown id, or someone else's, is simply nothing to remove.
public sealed record UnregisterPushDeviceCommand(Guid UserId, Guid DeviceId) : IRequest<Unit>;

internal sealed class UnregisterPushDeviceHandler(IPushDeviceRepository devices, IUnitOfWork unitOfWork)
    : IRequestHandler<UnregisterPushDeviceCommand, Unit>
{
    public async Task<Unit> Handle(UnregisterPushDeviceCommand request, CancellationToken ct)
    {
        var device = await devices.GetOwnedAsync(request.UserId, request.DeviceId, ct);
        if (device is null) return Unit.Value;

        devices.Remove(device);
        await unitOfWork.SaveChangesAsync(ct);
        return Unit.Value;
    }
}