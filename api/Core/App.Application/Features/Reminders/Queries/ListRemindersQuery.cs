using App.Application.Common.Messaging;
using App.Application.Common.Models;
using App.Domain.Reminders;
using FluentValidation;

namespace App.Application.Features.Reminders.Queries;

public sealed record ListRemindersQuery(
    Guid UserId,
    ReminderStatus? Status,
    string? Tag,
    int Page = 1,
    int PerPage = 20)
    : IRequest<PagedResult<ReminderDto>>;

internal sealed class ListRemindersValidator : AbstractValidator<ListRemindersQuery>
{
    public ListRemindersValidator()
    {
        RuleFor(x => x.Page).GreaterThanOrEqualTo(1);
        // Capped: without a maximum, ?perPage=1000000 is a free denial of service.
        RuleFor(x => x.PerPage).InclusiveBetween(1, PagedResult<ReminderDto>.MaxPerPage);
        RuleFor(x => x.Status).IsInEnum();
        RuleFor(x => x.Tag).MaximumLength(Tag.NameMaxLength);
    }
}

internal sealed class ListRemindersHandler(IReminderRepository reminders)
    : IRequestHandler<ListRemindersQuery, PagedResult<ReminderDto>>
{
    public async Task<PagedResult<ReminderDto>> Handle(ListRemindersQuery request, CancellationToken ct)
    {
        var tag = request.Tag is null ? null : ReminderRules.NormalizeTag(request.Tag);
        var page = await reminders.ListOwnedAsync(request.UserId, request.Status, tag, request.Page, request.PerPage,
            ct);

        // Two queries for the whole page (rows + their tags), never one query per row ("N+1").
        var tags = await reminders.GetTagNamesAsync(page.Items.Select(r => r.Id).ToList(), ct);
        return page.Map(r =>
            ReminderDto.From(r, tags.TryGetValue(r.Id, out var names) ? names : Array.Empty<string>()));
    }
}