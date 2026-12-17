using App.Application.Common.Abstractions;
using App.Application.Common.Exceptions;
using App.Application.Common.Messaging;

namespace App.Application.Features.Reminders.Commands;

public sealed record DeleteReminderCommand(Guid UserId, Guid Id) : IRequest<Unit>;

/// Into the trash: the row stays and the dispatcher skips it (NOT "IsDeleted"). The image
/// stays too, or a restore would bring the reminder back without it. Both go for good after
/// 30 days (EmptyTrashCommand) or from the trash page (DeleteReminderForeverCommand).
internal sealed class DeleteReminderHandler(IReminderRepository reminders, IUnitOfWork unitOfWork)
    : IRequestHandler<DeleteReminderCommand, Unit>
{
    public async Task<Unit> Handle(DeleteReminderCommand request, CancellationToken ct)
    {
        var reminder = await reminders.GetOwnedAsync(request.UserId, request.Id, ct)
                       ?? throw new NotFoundException("reminder_not_found");

        reminder.IsDeleted = true; // DeletedAt is stamped by the interceptor
        await unitOfWork.SaveChangesAsync(ct);
        return Unit.Value;
    }
}