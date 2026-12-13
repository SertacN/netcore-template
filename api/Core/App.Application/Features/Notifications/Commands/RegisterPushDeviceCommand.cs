using App.Application.Common.Abstractions;
using App.Application.Common.Messaging;
using App.Application.Common.Notifications;
using App.Domain.Notifications;
using FluentValidation;

namespace App.Application.Features.Notifications.Commands;

/// Returns the device's id: the app keeps it to unregister on sign-out.
public sealed record RegisterPushDeviceCommand(Guid UserId, string Provider, string Token) : IRequest<Guid>;

internal sealed class RegisterPushDeviceValidator : AbstractValidator<RegisterPushDeviceCommand>
{
    public RegisterPushDeviceValidator(IPushGateway push)
    {
        // Only services this server can actually send through: "fcm", "expo", "log"...
        RuleFor(x => x.Provider).NotEmpty().Must(push.Supports)
            .WithMessage("No push service named '{PropertyValue}' is enabled on this server.");
        RuleFor(x => x.Token).NotEmpty().MaximumLength(PushDevice.TokenMaxLength);
    }
}

/// Idempotent: the app calls it at every start. A token seen before moves to this user
/// (the phone signed in to another account), so a phone never gets someone else's messages.
internal sealed class RegisterPushDeviceHandler(IPushDeviceRepository devices, IUnitOfWork unitOfWork)
    : IRequestHandler<RegisterPushDeviceCommand, Guid>
{
    public async Task<Guid> Handle(RegisterPushDeviceCommand request, CancellationToken ct)
    {
        var device = await devices.GetByTokenAsync(request.Provider, request.Token, ct);
        if (device is null)
        {
            device = new PushDevice { UserId = request.UserId, Provider = request.Provider, Token = request.Token };
            devices.Add(device);
        }
        else
        {
            device.UserId = request.UserId;
        }

        await unitOfWork.SaveChangesAsync(ct);
        return device.Id;
    }
}