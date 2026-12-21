using App.Application.Common.Abstractions;
using App.Application.Common.Exceptions;
using App.Application.Common.Messaging;
using App.Domain.Users;
using FluentValidation;

namespace App.Application.Features.Auth.Registration;

/// For the create-user CLI command ONLY. It picks its own role and skips the confirmation mail,
/// so no controller may ever send it.
public sealed record CreateUserCommand(string Email, string Password, string Name, string Surname, UserRole Role)
    : IRequest<Guid>;

internal sealed class CreateUserValidator : AbstractValidator<CreateUserCommand>
{
    public CreateUserValidator()
    {
        RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(User.EmailMaxLength);
        RuleFor(x => x.Password).ValidPassword();
        RuleFor(x => x.Name).NotEmpty().MaximumLength(User.NameMaxLength);
        RuleFor(x => x.Surname).NotEmpty().MaximumLength(User.NameMaxLength);
        RuleFor(x => x.Role).IsInEnum();
    }
}

internal sealed class CreateUserHandler(
    IUserRepository users,
    IPasswordHasher hasher,
    IUnitOfWork unitOfWork,
    TimeProvider time) : IRequestHandler<CreateUserCommand, Guid>
{
    public async Task<Guid> Handle(CreateUserCommand request, CancellationToken ct)
    {
        var email = request.Email.Trim().ToLowerInvariant();
        if (await users.EmailExistsAsync(email, ct))
            throw new ConflictException("email_taken");

        var user = new User
        {
            Email = email,
            PasswordHash = hasher.Hash(request.Password),
            Name = request.Name.Trim(),
            Surname = request.Surname.Trim(),
            Role = request.Role,
            // Whoever can run a command on the server is trusted: no confirmation mail.
            EmailVerifiedAt = time.GetUtcNow().UtcDateTime,
        };
        users.Add(user);
        await unitOfWork.SaveChangesAsync(ct);
        return user.Id;
    }
}