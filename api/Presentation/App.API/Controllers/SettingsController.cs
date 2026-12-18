using App.API.Common;
using App.Application.Features.Settings;
using App.Application.Features.Settings.Commands;
using App.Application.Features.Settings.Queries;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace App.API.Controllers;

/// "me": there is no user id in the URL. Settings are always the caller's own.
[Authorize]
[Route("api/v1/me/settings")]
public sealed class SettingsController : ApiControllerBase
{
    [HttpGet]
    public async Task<ActionResult<UserSettingsDto>> Get(CancellationToken ct) =>
        await Sender.Send(new GetSettingsQuery(CurrentUserId), ct);

    // PUT: the settings page always sends the whole form.
    [HttpPut]
    public async Task<ActionResult<UserSettingsDto>> Update(UpdateSettingsRequest request, CancellationToken ct) =>
        await Sender.Send(new UpdateSettingsCommand(CurrentUserId, request.TimeZone, request.Language,
            request.EmailNotifications), ct);
}

public sealed record UpdateSettingsRequest(string? TimeZone, string? Language, bool EmailNotifications);