using App.Application.Common.Abstractions;
using App.Application.Common.Exceptions;
using App.Application.Common.Messaging;
using App.Application.Common.Observability;
using App.Application.Features.Auth.Emails;
using App.Domain.Users;
using FluentValidation;

namespace App.Application.Features.Auth.Registration;

/// Only an e-mail and a password: the name can be added later (UpdateProfile).
/// A blank optional field ("") is stored as null.
public sealed record RegisterCommand(
    string Email,
    string Password,
    string? Name = null,
    string? Surname = null,
    string? Phone = null) : IRequest<Unit>;

internal sealed class RegisterValidator : AbstractValidator<RegisterCommand>
{
    public RegisterValidator()
    {
        RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(User.EmailMaxLength);
        RuleFor(x => x.Password).ValidPassword();
        RuleFor(x => x.Name).MaximumLength(User.NameMaxLength);
        RuleFor(x => x.Surname).MaximumLength(User.NameMaxLength);
        RuleFor(x => x.Phone).Matches(User.PhonePattern).When(x => !string.IsNullOrWhiteSpace(x.Phone));
    }
}

internal sealed class RegisterHandler(
    IUserRepository users,
    IUserTokenRepository tokens,
    IPasswordHasher hasher,
    IUnitOfWork unitOfWork,
    AccountMailer mail,
    TimeProvider time) : IRequestHandler<RegisterCommand, Unit>
{
    public async Task<Unit> Handle(RegisterCommand request, CancellationToken ct)
    {
        var email = request.Email.Trim().ToLowerInvariant();
        var user = await users.GetByEmailAsync(email, ct);

        // Explicit on purpose: anyone can learn whether an address is registered by trying
        // to register it. If that matters for your product, answer 202 here too and mail the owner.
        if (user is { EmailVerifiedAt: not null })
            throw new ConflictException("email_taken");

        if (user is null)
        {
            user = new User
            {
                Email = email,
                PasswordHash = hasher.Hash(request.Password),
                Name = NullIfBlank(request.Name),
                Surname = NullIfBlank(request.Surname),
                Phone = NullIfBlank(request.Phone)
            };
            users.Add(user);
        }
        else
        {
            // Nobody has proven this address yet, so it is not "taken": whoever signs up again
            // gets it, and the earlier links stop working. Otherwise anyone could block it forever.
            user.Name = NullIfBlank(request.Name);
            user.Surname = NullIfBlank(request.Surname);
            user.Phone = NullIfBlank(request.Phone);
            user.PasswordHash = hasher.Hash(request.Password);
            await tokens.InvalidateAllAsync(user.Id, UserTokenPurpose.EmailVerification, time.GetUtcNow().UtcDateTime,
                ct);
        }

        await unitOfWork.SaveChangesAsync(ct);
        mail.Send(user.Id, AccountEmail.Verification);
        AppMetrics.SignUps.Add(1);
        return Unit.Value;
    }

    // A form sends an empty box as "": store "not given" as null, the way the column means it.
    private static string? NullIfBlank(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}