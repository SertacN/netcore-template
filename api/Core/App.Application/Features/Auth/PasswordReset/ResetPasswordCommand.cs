using App.Application.Common.Abstractions;
using App.Application.Common.Exceptions;
using App.Application.Common.Messaging;
using App.Domain.Users;
using FluentValidation;

namespace App.Application.Features.Auth.PasswordReset;

public sealed record ResetPasswordCommand(string Token, string NewPassword) : IRequest<Unit>;

internal sealed class ResetPasswordValidator : AbstractValidator<ResetPasswordCommand>
{
    public ResetPasswordValidator()
    {
        RuleFor(x => x.Token).NotEmpty().MaximumLength(OneTimeToken.MaxLength);
        RuleFor(x => x.NewPassword).ValidPassword();
    }
}

internal sealed class ResetPasswordHandler(
    IUserRepository users,
    IUserTokenRepository tokens,
    IRefreshTokenRepository refreshTokens,
    IPasswordHasher hasher,
    IUnitOfWork unitOfWork,
    TimeProvider time) : IRequestHandler<ResetPasswordCommand, Unit>
{
    public async Task<Unit> Handle(ResetPasswordCommand request, CancellationToken ct)
    {
        var now = time.GetUtcNow().UtcDateTime;
        var token = await tokens.FindUsableAsync(OneTimeToken.Hash(request.Token), UserTokenPurpose.PasswordReset, now,
            ct);

        if (token is null || !await tokens.TryMarkUsedAsync(token.Id, now, ct))
            throw new BadRequestException("invalid_token");

        var user = await users.GetByIdAsync(token.UserId, ct) ?? throw new BadRequestException("invalid_token");
        user.PasswordHash = hasher.Hash(request.NewPassword);
        user.EmailVerifiedAt ??= now; // the link reached the inbox: the address is proven too
        await unitOfWork.SaveChangesAsync(ct);

        // Whoever knew the old password is out: every session ends, the other reset links die.
        await refreshTokens.RevokeAllForUserAsync(user.Id, now, ct);
        await tokens.InvalidateAllAsync(user.Id, UserTokenPurpose.PasswordReset, now, ct);
        return Unit.Value;
    }
}