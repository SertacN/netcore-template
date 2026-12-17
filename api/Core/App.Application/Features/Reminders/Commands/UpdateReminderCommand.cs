using App.Application.Common.Abstractions;
using App.Application.Common.Exceptions;
using App.Application.Common.Messaging;
using App.Domain.Reminders;
using FluentValidation;

namespace App.Application.Features.Reminders.Commands;

/// PATCH semantics: a field left out (null) keeps its current value. Note: "" removes it. Tags: [] removes them all.
public sealed record UpdateReminderCommand(
    Guid UserId,
    Guid Id,
    string? Title,
    string? Note,
    DateTimeOffset? RemindAt,
    ReminderStatus? Status,
    string? ImageUrl,
    IReadOnlyList<string>? Tags) : IRequest<ReminderDto>;

internal sealed class UpdateReminderValidator : AbstractValidator<UpdateReminderCommand>
{
    public UpdateReminderValidator()
    {
        RuleFor(x => x.Title).NotEmpty().MaximumLength(Reminder.TitleMaxLength).When(x => x.Title is not null);
        RuleFor(x => x.Note).MaximumLength(Reminder.NoteMaxLength);
        // Triggered is the dispatcher's word, not the client's: a client may only reopen or finish.
        RuleFor(x => x.Status).IsInEnum().NotEqual(ReminderStatus.Triggered);
        RuleFor(x => x.ImageUrl).MaximumLength(Reminder.ImageUrlMaxLength);
        RuleFor(x => x.Tags).Must(t => t!.Count <= ReminderRules.MaxTags).When(x => x.Tags is not null);
        RuleForEach(x => x.Tags).NotEmpty().MaximumLength(Tag.NameMaxLength);
    }
}

internal sealed class UpdateReminderHandler(
    IReminderRepository reminders,
    ITagRepository tags,
    IUnitOfWork unitOfWork,
    IFileStorage storage,
    TimeProvider time)
    : IRequestHandler<UpdateReminderCommand, ReminderDto>
{
    public async Task<ReminderDto> Handle(UpdateReminderCommand request, CancellationToken ct)
    {
        // Ownership in the query: someone else's id is a 404, never a 403 (do not reveal it exists).
        var reminder = await reminders.GetOwnedAsync(request.UserId, request.Id, ct)
                       ?? throw new NotFoundException("reminder_not_found");

        var oldImageUrl = reminder.ImageUrl;

        if (request.Title is not null) reminder.Title = request.Title.Trim();
        if (request.Note is not null) reminder.Note = ReminderRules.NullIfBlank(request.Note);
        if (request.ImageUrl is not null) reminder.ImageUrl = request.ImageUrl;
        if (request.Status is not null) reminder.Status = request.Status.Value;

        if (request.RemindAt is not null)
        {
            var remindAt = request.RemindAt.Value.UtcDateTime;
            if (remindAt <= time.GetUtcNow().UtcDateTime)
                throw new BadRequestException("remind_at_in_past");

            // A new time (snooze, reschedule) re-arms it: the dispatcher will pick it up again.
            reminder.RemindAt = remindAt;
            reminder.Status = ReminderStatus.Pending;
        }

        var tagNames = request.Tags is not null
            ? await ReminderRules.ApplyTagsAsync(tags, reminders, request.UserId, reminder.Id, request.Tags, ct)
            : await ReminderRules.TagNamesAsync(reminders, reminder.Id, ct);

        await unitOfWork.SaveChangesAsync(ct);

        // The replaced image is now unreferenced. Deleting AFTER the save means a
        // failed update never destroys the image that is still in use.
        if (oldImageUrl is not null && oldImageUrl != reminder.ImageUrl)
            await storage.DeleteAsync(request.UserId.ToString(), oldImageUrl, ct);

        return ReminderDto.From(reminder, tagNames);
    }
}