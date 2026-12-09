using App.Application.Common.Messaging;
using App.Application.Features.Auth.Emails;
using App.Domain.Users;
using FluentValidation;

namespace App.Application.Features.Auth.Registration;

public sealed record ResendVerificationCommand(string Email) : IRequest<Unit>;

internal sealed class ResendVerificationValidator : AbstractValidator<ResendVerificationCommand>
{
    public ResendVerificationValidator() =>
        RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(User.EmailMaxLength);
}

/// Always "accepted": the answer never tells whether the address is registered.
internal sealed class ResendVerificationHandler(IUserRepository users, AccountMailer mail)
    : IRequestHandler<ResendVerificationCommand, Unit>
{
    public async Task<Unit> Handle(ResendVerificationCommand request, CancellationToken ct)
    {
        var user = await users.GetByEmailAsync(request.Email.Trim().ToLowerInvariant(), ct);
        if (user is { EmailVerifiedAt: null })
            mail.Send(user.Id, AccountEmail.Verification);

        return Unit.Value;
    }
}