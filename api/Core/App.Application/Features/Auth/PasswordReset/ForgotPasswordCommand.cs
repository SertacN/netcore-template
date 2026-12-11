using App.Application.Common.Messaging;
using App.Application.Features.Auth.Emails;
using App.Domain.Users;
using FluentValidation;

namespace App.Application.Features.Auth.PasswordReset;

public sealed record ForgotPasswordCommand(string Email) : IRequest<Unit>;

internal sealed class ForgotPasswordValidator : AbstractValidator<ForgotPasswordCommand>
{
    public ForgotPasswordValidator() =>
        RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(User.EmailMaxLength);
}

/// Always "accepted", like ResendVerification. Unconfirmed, suspended, deletion-pending and
/// password-less (Google / Apple) users get the mail too: the link proves the address, so it
/// is also how a Google user first sets a password from the sign-in page. Resetting does not
/// sign in, so it ends neither a suspension nor a pending deletion: the next sign-in does.
internal sealed class ForgotPasswordHandler(IUserRepository users, AccountMailer mail)
    : IRequestHandler<ForgotPasswordCommand, Unit>
{
    public async Task<Unit> Handle(ForgotPasswordCommand request, CancellationToken ct)
    {
        var user = await users.GetByEmailAsync(request.Email.Trim().ToLowerInvariant(), ct);
        if (user is not null)
            mail.Send(user.Id, AccountEmail.PasswordReset);

        return Unit.Value;
    }
}