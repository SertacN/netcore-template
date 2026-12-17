using App.Application.Common.Abstractions;
using App.Application.Common.Exceptions;
using App.Application.Common.Messaging;

namespace App.Application.Features.Reminders.Commands;

public sealed record DeleteReminderForeverCommand(Guid UserId, Guid Id) : IRequest<Unit>;

/// Only from the trash: "delete" first, then this. The row goes (its tag links by cascade),
/// then the image: a failed file delete leaves an orphan file, never a row without its image.
internal sealed class DeleteReminderForeverHandler(
    IReminderRepository reminders,
    IUnitOfWork unitOfWork,
    IFileStorage storage)
    : IRequestHandler<DeleteReminderForeverCommand, Unit>
{
    public async Task<Unit> Handle(DeleteReminderForeverCommand request, CancellationToken ct)
    {
        var reminder = await reminders.GetOwnedDeletedAsync(request.UserId, request.Id, ct)
                       ?? throw new NotFoundException("reminder_not_found");

        reminders.Remove(reminder);
        await unitOfWork.SaveChangesAsync(ct);
        await storage.DeleteAsync(request.UserId.ToString(), reminder.ImageUrl, ct);
        return Unit.Value;
    }
}