using App.Application.Common.Emails;
using App.Application.Common.Messaging;

namespace App.Application.Features.Emails.Queries;

/// Key null: a template being created in the panel, which gets the recipient's details.
public sealed record ListEmailVariablesQuery(string? Key) : IRequest<IReadOnlyList<EmailVariable>>;

internal sealed class ListEmailVariablesHandler : IRequestHandler<ListEmailVariablesQuery, IReadOnlyList<EmailVariable>>
{
    public Task<IReadOnlyList<EmailVariable>> Handle(ListEmailVariablesQuery request, CancellationToken ct) =>
        Task.FromResult(EmailTemplateRules.VariablesFor(request.Key));
}