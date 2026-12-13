using App.API.Common;
using App.Application.Features.Notifications.Commands;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace App.API.Controllers;

[Authorize]
[Route("api/v1/me")]
public sealed class NotificationsController : ApiControllerBase
{
    // PUT: calling it again with the same token changes nothing (idempotent).
    [HttpPut("push-devices")]
    public async Task<ActionResult<PushDeviceResponse>> RegisterDevice(RegisterPushDeviceRequest request,
        CancellationToken ct) =>
        new PushDeviceResponse(
            await Sender.Send(new RegisterPushDeviceCommand(CurrentUserId, request.Provider, request.Token), ct));

    [HttpDelete("push-devices/{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> UnregisterDevice(Guid id, CancellationToken ct)
    {
        await Sender.Send(new UnregisterPushDeviceCommand(CurrentUserId, id), ct);
        return NoContent();
    }

    [HttpPost("notifications/test")]
    [ProducesResponseType(StatusCodes.Status202Accepted)]
    public async Task<IActionResult> SendTest(CancellationToken ct)
    {
        await Sender.Send(new SendTestNotificationCommand(CurrentUserId), ct);
        return Accepted();
    }
}

public sealed record RegisterPushDeviceRequest(string Provider, string Token);

public sealed record PushDeviceResponse(Guid Id);