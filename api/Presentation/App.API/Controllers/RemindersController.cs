using App.API.Common;
using App.Application.Common.Models;
using App.Application.Features.Reminders;
using App.Application.Features.Reminders.Commands;
using App.Application.Features.Reminders.Queries;
using App.Domain.Reminders;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace App.API.Controllers;

/// [Authorize] on the class: the audience is visible at a glance.
[Authorize]
[Route("api/v1/reminders")]
public sealed class RemindersController : ApiControllerBase
{
    [HttpGet]
    public async Task<ActionResult<PagedResult<ReminderDto>>> List([FromQuery] ListRemindersRequest request,
        CancellationToken ct) =>
        await Sender.Send(
            new ListRemindersQuery(CurrentUserId, request.Status, request.Tag, request.Page, request.PerPage), ct);

    // ":guid" = an id that is not a GUID never reaches a handler (the router answers 404).
    [HttpGet("{id:guid}")]
    public async Task<ActionResult<ReminderDto>> Get(Guid id, CancellationToken ct) =>
        await Sender.Send(new GetReminderQuery(CurrentUserId, id), ct);

    [HttpPost]
    [ProducesResponseType<ReminderDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<ReminderDto>> Create(CreateReminderRequest request, CancellationToken ct)
    {
        var reminder = await Sender.Send(
            new CreateReminderCommand(
                CurrentUserId, request.Title, request.Note, request.RemindAt, request.ImageUrl, request.Tags), ct);
        return CreatedAtAction(nameof(Get), new { id = reminder.Id }, reminder);
    }

    [HttpPatch("{id:guid}")]
    public async Task<ActionResult<ReminderDto>> Update(Guid id, UpdateReminderRequest request, CancellationToken ct) =>
        await Sender.Send(
            new UpdateReminderCommand(
                CurrentUserId, id, request.Title, request.Note, request.RemindAt, request.Status,
                request.ImageUrl, request.Tags), ct);

    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        await Sender.Send(new DeleteReminderCommand(CurrentUserId, id), ct);
        return NoContent();
    }

    // The trash: deleted reminders, the last deleted first. Each goes for good at its purgeAt.
    [HttpGet("trash")]
    public async Task<ActionResult<PagedResult<ReminderDto>>> ListTrash(
        [FromQuery] int page = 1, [FromQuery] int perPage = 20, CancellationToken ct = default) =>
        await Sender.Send(new ListReminderTrashQuery(CurrentUserId, page, perPage), ct);

    [HttpPost("{id:guid}/restore")]
    public async Task<ActionResult<ReminderDto>> Restore(Guid id, CancellationToken ct) =>
        await Sender.Send(new RestoreReminderCommand(CurrentUserId, id), ct);

    [HttpDelete("trash/{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> DeleteForever(Guid id, CancellationToken ct)
    {
        await Sender.Send(new DeleteReminderForeverCommand(CurrentUserId, id), ct);
        return NoContent();
    }
}

// What the client may send. The owner (UserId) is never among it: it comes from the token.
public sealed class ListRemindersRequest
{
    public int Page { get; init; } = 1;
    public int PerPage { get; init; } = 20;
    public ReminderStatus? Status { get; init; }
    public string? Tag { get; init; }
}

public sealed record CreateReminderRequest(
    string Title,
    string? Note,
    DateTimeOffset? RemindAt,
    string? ImageUrl,
    IReadOnlyList<string>? Tags);

public sealed record UpdateReminderRequest(
    string? Title,
    string? Note,
    DateTimeOffset? RemindAt,
    ReminderStatus? Status,
    string? ImageUrl,
    IReadOnlyList<string>? Tags);