using App.Application.Common.Abstractions;
using App.Application.Common.Exceptions;
using App.Application.Common.Messaging;
using App.Domain.Reminders;
using FluentValidation;

namespace App.Application.Features.Reminders.Commands;

/// RemindAt is a DateTimeOffset: "2026-12-01T09:00:00+03:00" and "2026-12-01T06:00:00Z"
/// are the same moment, and both arrive here correctly. It is stored as UTC.
public sealed record CreateReminderCommand(
    Guid UserId,
    string Title,
    string? Note,
    DateTimeOffset? RemindAt,
    string? ImageUrl,
    IReadOnlyList<string>? Tags)
    : IRequest<ReminderDto>;

internal sealed class CreateReminderValidator : AbstractValidator<CreateReminderCommand>
{
    public CreateReminderValidator()
    {
        RuleFor(x => x.Title).NotEmpty().MaximumLength(Reminder.TitleMaxLength);
        RuleFor(x => x.Note).MaximumLength(Reminder.NoteMaxLength);
        RuleFor(x => x.RemindAt).NotNull();
        RuleFor(x => x.ImageUrl).MaximumLength(Reminder.ImageUrlMaxLength);
        RuleFor(x => x.Tags).Must(t => t!.Count <= ReminderRules.MaxTags).When(x => x.Tags is not null);
        RuleForEach(x => x.Tags).NotEmpty().MaximumLength(Tag.NameMaxLength);
    }
}

internal sealed class CreateReminderHandler(
    IReminderRepository reminders,
    ITagRepository tags,
    IUnitOfWork unitOfWork,
    TimeProvider time)
    : IRequestHandler<CreateReminderCommand, ReminderDto>
{
    public async Task<ReminderDto> Handle(CreateReminderCommand request, CancellationToken ct)
    {
        var remindAt = request.RemindAt!.Value.UtcDateTime;
        if (remindAt <= time.GetUtcNow().UtcDateTime)
            throw new BadRequestException("remind_at_in_past");

        var reminder = new Reminder
        {
            UserId = request.UserId,
            Title = request.Title.Trim(),
            Note = ReminderRules.NullIfBlank(request.Note),
            RemindAt = remindAt,
            ImageUrl = request.ImageUrl,
        };
        reminders.Add(reminder);

        var tagNames = await ReminderRules.ApplyTagsAsync(
            tags, reminders, request.UserId, reminder.Id, request.Tags ?? Array.Empty<string>(), ct);

        // Reminder, new tags and join rows: one SaveChangesAsync, one transaction.
        // No job is queued here: the dispatcher finds the reminder when its time comes.
        await unitOfWork.SaveChangesAsync(ct);

        return ReminderDto.From(reminder, tagNames);
    }
}