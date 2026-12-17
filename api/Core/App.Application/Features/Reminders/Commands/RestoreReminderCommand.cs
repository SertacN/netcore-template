using App.Application.Common.Abstractions;
using App.Application.Common.Exceptions;
using App.Application.Common.Messaging;

namespace App.Application.Features.Reminders.Commands;

public sealed record RestoreReminderCommand(Guid UserId, Guid Id) : IRequest<ReminderDto>;

/// Back from the trash, with its tags and image. A pending reminder whose time passed while it
/// was in the trash fires at the dispatcher's next round.
internal sealed class RestoreReminderHandler(IReminderRepository reminders, IUnitOfWork unitOfWork)
    : IRequestHandler<RestoreReminderCommand, ReminderDto>
{
    public async Task<ReminderDto> Handle(RestoreReminderCommand request, CancellationToken ct)
    {
        var reminder = await reminders.GetOwnedDeletedAsync(request.UserId, request.Id, ct)
                       ?? throw new NotFoundException("reminder_not_found");

        reminder.IsDeleted = false; // the interceptor clears DeletedAt
        await unitOfWork.SaveChangesAsync(ct);
        return ReminderDto.From(reminder, await ReminderRules.TagNamesAsync(reminders, reminder.Id, ct));
    }
}