using App.Application.Common.Abstractions;
using App.Application.Common.Exceptions;
using App.Application.Common.Messaging;
using App.Domain.Users;
using FluentValidation;

namespace App.Application.Features.Auth.Profile;

/// null = leave unchanged. Name, Surname, Phone: "" removes it.
/// CurrentPassword: needed only when the user already has a password.
public sealed record UpdateProfileCommand(
    Guid UserId,
    string? Name,
    string? Surname,
    string? Phone,
    string? CurrentPassword,
    string? NewPassword) : IRequest<ProfileUpdate>;

/// Session is set only when the password changed: the caller must store the new pair.
public sealed record ProfileUpdate(UserDto User, AuthSession? Session);

internal sealed class UpdateProfileValidator : AbstractValidator<UpdateProfileCommand>
{
    public UpdateProfileValidator()
    {
        RuleFor(x => x.Name).MaximumLength(User.NameMaxLength);
        RuleFor(x => x.Surname).MaximumLength(User.NameMaxLength);
        RuleFor(x => x.Phone).Matches(User.PhonePattern).When(x => !string.IsNullOrWhiteSpace(x.Phone));
        RuleFor(x => x.NewPassword!).ValidPassword().When(x => x.NewPassword is not null);
    }
}

internal sealed class UpdateProfileHandler(
    IUserRepository users,
    IRefreshTokenRepository refreshTokens,
    IPasswordHasher hasher,
    IUnitOfWork unitOfWork,
    SessionIssuer sessions,
    TimeProvider time) : IRequestHandler<UpdateProfileCommand, ProfileUpdate>
{
    public async Task<ProfileUpdate> Handle(UpdateProfileCommand request, CancellationToken ct)
    {
        var user = await users.GetByIdAsync(request.UserId, ct) ?? throw new UnauthorizedException("unauthorized");

        // A Google / Apple user without a password sets the first one without a current one.
        if (request.NewPassword is not null && user.PasswordHash is not null &&
            !hasher.Verify(request.CurrentPassword ?? "", user.PasswordHash))
            throw new BadRequestException("invalid_current_password");

        if (request.Name is not null)
            user.Name = string.IsNullOrWhiteSpace(request.Name) ? null : request.Name.Trim();
        if (request.Surname is not null)
            user.Surname = string.IsNullOrWhiteSpace(request.Surname) ? null : request.Surname.Trim();
        if (request.Phone is not null)
            user.Phone = string.IsNullOrWhiteSpace(request.Phone) ? null : request.Phone;

        if (request.NewPassword is null)
        {
            await unitOfWork.SaveChangesAsync(ct);
            return new ProfileUpdate(UserDto.From(user), null);
        }

        user.PasswordHash = hasher.Hash(request.NewPassword);
        await unitOfWork.SaveChangesAsync(ct);

        // A new password signs out every device... except this one, which gets a fresh pair.
        await refreshTokens.RevokeAllForUserAsync(user.Id, time.GetUtcNow().UtcDateTime, ct);
        var session = await sessions.IssueAsync(user, Guid.CreateVersion7(), ct);
        return new ProfileUpdate(session.User, session);
    }
}