using App.Application.Common.Messaging;
using App.Application.Common.Models;
using FluentValidation;

namespace App.Application.Features.Reminders.Queries;

public sealed record ListReminderTrashQuery(Guid UserId, int Page = 1, int PerPage = 20)
    : IRequest<PagedResult<ReminderDto>>;

internal sealed class ListReminderTrashValidator : AbstractValidator<ListReminderTrashQuery>
{
    public ListReminderTrashValidator()
    {
        RuleFor(x => x.Page).GreaterThanOrEqualTo(1);
        RuleFor(x => x.PerPage).InclusiveBetween(1, PagedResult<ReminderDto>.MaxPerPage);
    }
}

internal sealed class ListReminderTrashHandler(IReminderRepository reminders)
    : IRequestHandler<ListReminderTrashQuery, PagedResult<ReminderDto>>
{
    public async Task<PagedResult<ReminderDto>> Handle(ListReminderTrashQuery request, CancellationToken ct)
    {
        var page = await reminders.ListOwnedDeletedAsync(request.UserId, request.Page, request.PerPage, ct);
        var tags = await reminders.GetTagNamesAsync(page.Items.Select(r => r.Id).ToList(), ct);
        return page.Map(r =>
            ReminderDto.From(r, tags.TryGetValue(r.Id, out var names) ? names : Array.Empty<string>()));
    }
}