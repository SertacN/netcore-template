using App.Application.Common.Exceptions;
using App.Application.Common.Messaging;

namespace App.Application.Features.Reminders.Queries;

public sealed record GetReminderQuery(Guid UserId, Guid Id) : IRequest<ReminderDto>;

internal sealed class GetReminderHandler(IReminderRepository reminders) : IRequestHandler<GetReminderQuery, ReminderDto>
{
    public async Task<ReminderDto> Handle(GetReminderQuery request, CancellationToken ct)
    {
        var reminder = await reminders.GetOwnedAsync(request.UserId, request.Id, ct)
                       ?? throw new NotFoundException("reminder_not_found");
        return ReminderDto.From(reminder, await ReminderRules.TagNamesAsync(reminders, reminder.Id, ct));
    }
}