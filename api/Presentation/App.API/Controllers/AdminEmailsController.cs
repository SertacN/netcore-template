using App.API.Common;
using App.Application.Common.Emails;
using App.Application.Features.Emails;
using App.Application.Features.Emails.Commands;
using App.Application.Features.Emails.Queries;
using App.Domain.Users;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace App.API.Controllers;

/// The panel's mail pages. Admins only: a template is what every user receives.
[Authorize(Roles = Roles.Admin)]
[Route("api/v1/admin/emails")]
public sealed class AdminEmailsController : ApiControllerBase
{
    // Ok(...): an interface (IReadOnlyList) does not convert to ActionResult<T> by itself.
    [HttpGet("templates")]
    public async Task<ActionResult<IReadOnlyList<EmailTemplateSummaryDto>>> List(CancellationToken ct) =>
        Ok(await Sender.Send(new ListEmailTemplatesQuery(), ct));

    // The placeholders the editor lists: a system template's own, or (no key) a new template's.
    [HttpGet("templates/variables")]
    public async Task<ActionResult<IReadOnlyList<EmailVariable>>> Variables([FromQuery] string? key,
        CancellationToken ct) =>
        Ok(await Sender.Send(new ListEmailVariablesQuery(key), ct));

    [HttpGet("templates/{key}/{language}")]
    public async Task<ActionResult<EmailTemplateDto>> Get(string key, string language, CancellationToken ct) =>
        await Sender.Send(new GetEmailTemplateQuery(key, language), ct);

    [HttpPut("templates/{key}/{language}")]
    public async Task<ActionResult<EmailTemplateDto>> Save(
        string key, string language, SaveEmailTemplateRequest request, CancellationToken ct) =>
        await Sender.Send(new SaveEmailTemplateCommand(key, language, request.Name, request.Subject, request.Body), ct);

    [HttpDelete("templates/{key}/{language}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> DeleteLanguage(string key, string language, CancellationToken ct)
    {
        await Sender.Send(new DeleteEmailTemplateCommand(key, language), ct);
        return NoContent();
    }

    [HttpDelete("templates/{key}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Delete(string key, CancellationToken ct)
    {
        await Sender.Send(new DeleteEmailTemplateCommand(key, null), ct);
        return NoContent();
    }

    [HttpPost("preview")]
    public async Task<ActionResult<EmailPreviewDto>> Preview(PreviewEmailRequest request, CancellationToken ct) =>
        await Sender.Send(new PreviewEmailQuery(request.TemplateKey, request.Subject, request.Body), ct);

    // 202: the mails are queued, not sent yet.
    [HttpPost("send")]
    [ProducesResponseType<SendEmailResult>(StatusCodes.Status202Accepted)]
    public async Task<IActionResult> Send(SendEmailRequest request, CancellationToken ct) =>
        Accepted(await Sender.Send(
            new SendEmailCommand(request.UserIds ?? [], request.Addresses ?? [], request.Subject, request.Body), ct));
}

public sealed record SaveEmailTemplateRequest(string? Name, string Subject, string Body);

public sealed record PreviewEmailRequest(string? TemplateKey, string Subject, string Body);

public sealed record SendEmailRequest(
    IReadOnlyList<Guid>? UserIds,
    IReadOnlyList<string>? Addresses,
    string Subject,
    string Body);